BEGIN;

CREATE FUNCTION pulperia.proteger_escritura() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION USING ERRCODE = 'P0001',
        MESSAGE = format('%s directo no permitido en %s', TG_OP, TG_TABLE_NAME);
END;
$$;

CREATE TRIGGER inventario_desde_movimientos
BEFORE INSERT OR UPDATE OR DELETE ON pulperia.inventarios
FOR EACH ROW WHEN (pg_trigger_depth() = 0)
EXECUTE FUNCTION pulperia.proteger_escritura();

CREATE TRIGGER inventario_sin_vaciado BEFORE TRUNCATE ON pulperia.inventarios
FOR EACH STATEMENT EXECUTE FUNCTION pulperia.proteger_escritura();

CREATE TRIGGER ingreso_inmutable BEFORE UPDATE OR DELETE OR TRUNCATE ON pulperia.ingresos_inventario
FOR EACH STATEMENT EXECUTE FUNCTION pulperia.proteger_escritura();

CREATE TRIGGER reserva_sin_borrado BEFORE DELETE OR TRUNCATE ON pulperia.reservas
FOR EACH STATEMENT EXECUTE FUNCTION pulperia.proteger_escritura();

CREATE FUNCTION pulperia.aplicar_ingreso() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pulperia AS $$
BEGIN
    IF NEW.cantidad <= 0 THEN
        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'La cantidad del ingreso debe ser positiva';
    END IF;

    INSERT INTO inventarios (sucursal_id, producto_id, disponible)
    VALUES (NEW.sucursal_id, NEW.producto_id, NEW.cantidad)
    ON CONFLICT (sucursal_id, producto_id) DO UPDATE
        SET disponible = inventarios.disponible + EXCLUDED.disponible;
    RETURN NEW;
END;
$$;

CREATE TRIGGER ingreso_suma_disponible AFTER INSERT ON pulperia.ingresos_inventario
FOR EACH ROW EXECUTE FUNCTION pulperia.aplicar_ingreso();

CREATE FUNCTION pulperia.registrar_reserva() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pulperia AS $$
DECLARE
    regla productos%ROWTYPE;
BEGIN
    IF NEW.estado IS DISTINCT FROM 'RESERVADO' OR NEW.cantidad <= 0 THEN
        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'La reserva debe iniciar en RESERVADO con cantidad positiva';
    END IF;

    -- Serializa las reservas del producto, incluso entre sucursales.
    -- La escritura fuerza un error reintentable si la sesión usa una instantánea anterior.
    UPDATE productos SET maximo_por_cliente = maximo_por_cliente
    WHERE id = NEW.producto_id RETURNING * INTO regla;
    IF NOT FOUND THEN
        RAISE EXCEPTION USING ERRCODE = '23503', MESSAGE = 'El producto no existe';
    END IF;
    IF NOT regla.activo
       OR NOT EXISTS (SELECT 1 FROM sucursales WHERE id = NEW.sucursal_id AND activa)
       OR NOT EXISTS (SELECT 1 FROM clientes WHERE id = NEW.cliente_id AND activo) THEN
        RAISE EXCEPTION 'La reserva requiere un producto, una sucursal y un cliente activos';
    END IF;

    NEW.reservada_en := clock_timestamp();
    NEW.vence_en := NEW.reservada_en + make_interval(mins => regla.vigencia_minutos);
    RETURN NEW;
END;
$$;

CREATE TRIGGER reserva_inicializar BEFORE INSERT ON pulperia.reservas
FOR EACH ROW EXECUTE FUNCTION pulperia.registrar_reserva();

CREATE FUNCTION pulperia.aplicar_reserva() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pulperia AS $$
BEGIN
    IF (SELECT SUM(cantidad) FROM reservas WHERE cliente_id = NEW.cliente_id
        AND producto_id = NEW.producto_id AND estado = 'RESERVADO') >
       (SELECT maximo_por_cliente FROM productos WHERE id = NEW.producto_id) THEN
        RAISE EXCEPTION 'La reserva supera el máximo permitido por cliente para este producto';
    END IF;

    UPDATE inventarios
    SET disponible = disponible - NEW.cantidad, reservado = reservado + NEW.cantidad
    WHERE sucursal_id = NEW.sucursal_id AND producto_id = NEW.producto_id AND disponible >= NEW.cantidad;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Inventario disponible insuficiente en la sucursal';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER reserva_resta_disponible AFTER INSERT ON pulperia.reservas
FOR EACH ROW EXECUTE FUNCTION pulperia.aplicar_reserva();

CREATE FUNCTION pulperia.cerrar_reserva() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pulperia AS $$
DECLARE
    instante timestamptz := clock_timestamp();
BEGIN
    IF OLD.estado <> 'RESERVADO'
       OR NEW.estado IS NULL OR NEW.estado NOT IN ('COMPRADO', 'CANCELADO')
       OR (NEW.id, NEW.cliente_id, NEW.sucursal_id, NEW.producto_id, NEW.cantidad, NEW.reservada_en, NEW.vence_en)
          IS DISTINCT FROM
          (OLD.id, OLD.cliente_id, OLD.sucursal_id, OLD.producto_id, OLD.cantidad, OLD.reservada_en, OLD.vence_en) THEN
        RAISE EXCEPTION 'Solo se puede cerrar una reserva pendiente mediante un cambio de estado';
    END IF;

    IF NEW.estado = 'CANCELADO' AND instante < OLD.vence_en THEN
        RAISE EXCEPTION 'La cancelación requiere una reserva vencida';
    END IF;
    IF NEW.estado = 'COMPRADO' AND instante >= OLD.vence_en THEN
        RAISE EXCEPTION 'La reserva ya venció';
    END IF;

    UPDATE inventarios
    SET reservado = reservado - OLD.cantidad,
        disponible = disponible + CASE WHEN NEW.estado = 'CANCELADO' THEN OLD.cantidad ELSE 0 END
    WHERE sucursal_id = OLD.sucursal_id AND producto_id = OLD.producto_id;
    RETURN NEW;
END;
$$;

CREATE TRIGGER reserva_flujo_estado BEFORE UPDATE ON pulperia.reservas
FOR EACH ROW EXECUTE FUNCTION pulperia.cerrar_reserva();

COMMIT;
