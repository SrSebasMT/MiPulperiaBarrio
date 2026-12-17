-- Ejecutar completo como user_06 en advanced_programming.
BEGIN;

DO $validar$
BEGIN
    IF current_database() <> 'advanced_programming' OR current_user <> 'user_06' THEN
        RAISE EXCEPTION 'Use la base advanced_programming con el usuario user_06';
    END IF;
END;
$validar$;

ALTER TABLE user_06.productos
    ADD COLUMN IF NOT EXISTS existencia_minima integer NOT NULL DEFAULT 1 CHECK (existencia_minima >= 1);

ALTER TABLE user_06.reservas
    ADD COLUMN IF NOT EXISTS cerrada_en timestamptz
    CHECK (estado <> 'RESERVADO' OR cerrada_en IS NULL);

CREATE OR REPLACE VIEW user_06.vw_productos_inventario AS
SELECT p.id AS producto_id, p.codigo AS codigo_producto, p.nombre AS producto,
       p.atributos, p.maximo_por_cliente, p.vigencia_minutos, p.activo AS producto_activo,
       s.id AS sucursal_id, s.codigo AS codigo_sucursal, s.nombre AS sucursal,
       s.ubicacion, s.activa AS sucursal_activa,
       COALESCE(i.disponible, 0) AS disponible, COALESCE(i.reservado, 0) AS reservado,
       p.existencia_minima
FROM user_06.productos AS p
LEFT JOIN user_06.inventarios AS i ON i.producto_id = p.id
LEFT JOIN user_06.sucursales AS s ON s.id = i.sucursal_id;

CREATE OR REPLACE FUNCTION user_06.bloqueo_reservas_cliente(p_cliente bigint)
RETURNS timestamptz
LANGUAGE sql STABLE SET search_path = pg_catalog, user_06, pg_temp AS $bloqueo$
    WITH ultima_compra AS (
        SELECT max(COALESCE(cerrada_en, reservada_en)) AS fecha
        FROM reservas
        WHERE cliente_id = p_cliente AND estado = 'COMPRADO'
    )
    SELECT max(r.vence_en) + interval '30 minutes'
    FROM reservas r CROSS JOIN ultima_compra c
    WHERE r.cliente_id = p_cliente AND r.estado = 'CANCELADO'
      AND r.vence_en > statement_timestamp() - interval '24 hours'
      AND (c.fecha IS NULL OR r.vence_en > c.fecha)
    HAVING count(*) >= 3 AND max(r.vence_en) + interval '30 minutes' > statement_timestamp();
$bloqueo$;

CREATE OR REPLACE FUNCTION user_06.aplicar_reserva() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, user_06, pg_temp AS $reserva$
DECLARE
    minimo integer;
    maximo integer;
    bloqueo timestamptz;
BEGIN
    bloqueo := bloqueo_reservas_cliente(NEW.cliente_id);
    IF bloqueo IS NOT NULL THEN
        RAISE EXCEPTION 'El cliente no puede reservar hasta el %.',
            to_char(bloqueo AT TIME ZONE 'America/Costa_Rica', 'DD/MM/YYYY HH24:MI');
    END IF;

    SELECT existencia_minima, maximo_por_cliente INTO STRICT minimo, maximo
    FROM productos WHERE id = NEW.producto_id;
    IF (SELECT SUM(cantidad) FROM reservas WHERE cliente_id = NEW.cliente_id
        AND producto_id = NEW.producto_id AND estado = 'RESERVADO') > maximo THEN
        RAISE EXCEPTION 'La reserva supera el máximo permitido por cliente para este producto';
    END IF;

    UPDATE inventarios
    SET disponible = disponible - NEW.cantidad, reservado = reservado + NEW.cantidad
    WHERE sucursal_id = NEW.sucursal_id AND producto_id = NEW.producto_id
      AND disponible - NEW.cantidad >= minimo;
    IF NOT FOUND THEN
        IF EXISTS (SELECT 1 FROM inventarios
                   WHERE sucursal_id = NEW.sucursal_id AND producto_id = NEW.producto_id
                     AND disponible >= NEW.cantidad) THEN
            RAISE EXCEPTION 'La reserva debe dejar al menos % unidad(es) disponibles en la sucursal.', minimo;
        END IF;
        RAISE EXCEPTION 'Inventario disponible insuficiente en la sucursal';
    END IF;

    RETURN NEW;
END;
$reserva$;

-- Las escrituras directas conservan las mismas reglas que los formularios.

CREATE OR REPLACE FUNCTION user_06.cerrar_reserva() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, user_06, pg_temp AS $cierre$
DECLARE
    instante timestamptz := clock_timestamp();
BEGIN
    IF OLD.estado <> 'RESERVADO'
       OR NEW.estado IS NULL OR NEW.estado NOT IN ('COMPRADO', 'CANCELADO')
       OR (NEW.id, NEW.cliente_id, NEW.sucursal_id, NEW.producto_id, NEW.cantidad,
           NEW.reservada_en, NEW.vence_en, NEW.cerrada_en)
          IS DISTINCT FROM
          (OLD.id, OLD.cliente_id, OLD.sucursal_id, OLD.producto_id, OLD.cantidad,
           OLD.reservada_en, OLD.vence_en, OLD.cerrada_en) THEN
        RAISE EXCEPTION 'Solo se puede cerrar una reserva pendiente mediante un cambio de estado';
    END IF;

    IF NEW.estado = 'CANCELADO' THEN
        IF instante < OLD.vence_en THEN
            RAISE EXCEPTION 'La cancelación requiere una reserva vencida';
        END IF;
        -- El cierre de una reserva vencida se ejecuta dentro del trigger de vencimientos.
        IF pg_trigger_depth() <> 2 THEN
            RAISE EXCEPTION 'Use el proceso de vencimientos para cancelar reservas';
        END IF;
    ELSIF instante >= OLD.vence_en THEN
        RAISE EXCEPTION 'La reserva ya venció';
    END IF;

    UPDATE inventarios
    SET reservado = reservado - OLD.cantidad,
        disponible = disponible + CASE WHEN NEW.estado = 'CANCELADO' THEN OLD.cantidad ELSE 0 END
    WHERE sucursal_id = OLD.sucursal_id AND producto_id = OLD.producto_id;
    NEW.cerrada_en := instante;
    RETURN NEW;
END;
$cierre$;

CREATE OR REPLACE VIEW user_06.lotes_vencimientos AS
SELECT NULL::integer AS maximo, NULL::integer AS canceladas
WHERE false;

CREATE OR REPLACE FUNCTION user_06.procesar_lote_vencimientos()
RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, user_06, pg_temp AS $vencimiento$
DECLARE
    cantidad integer;
BEGIN
    IF NEW.maximo IS NULL OR NEW.maximo NOT BETWEEN 1 AND 100 THEN
        RAISE EXCEPTION 'El lote de vencimientos debe ser de 1 a 100 reservas';
    END IF;

    WITH vencidas AS (
        SELECT id
        FROM reservas
        WHERE estado = 'RESERVADO' AND vence_en <= statement_timestamp()
        ORDER BY vence_en, id
        LIMIT NEW.maximo
        FOR UPDATE SKIP LOCKED
    )
    UPDATE reservas r
    SET estado = 'CANCELADO'
    FROM vencidas v
    WHERE r.id = v.id;
    GET DIAGNOSTICS cantidad = ROW_COUNT;
    NEW.canceladas := cantidad;
    RETURN NEW;
END;
$vencimiento$;

CREATE OR REPLACE TRIGGER procesar_lote_vencimientos
INSTEAD OF INSERT ON user_06.lotes_vencimientos
FOR EACH ROW EXECUTE FUNCTION user_06.procesar_lote_vencimientos();

CREATE OR REPLACE FUNCTION user_06.cancelar_reservas_vencidas(p_maximo integer)
RETURNS integer
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog, user_06, pg_temp AS $lote$
DECLARE
    cantidad integer;
BEGIN
    INSERT INTO lotes_vencimientos (maximo) VALUES (p_maximo)
    RETURNING canceladas INTO cantidad;
    RETURN cantidad;
END;
$lote$;

REVOKE ALL ON FUNCTION user_06.bloqueo_reservas_cliente(bigint) FROM PUBLIC;
REVOKE ALL ON FUNCTION user_06.procesar_lote_vencimientos() FROM PUBLIC;
REVOKE ALL ON FUNCTION user_06.cancelar_reservas_vencidas(integer) FROM PUBLIC;

COMMIT;
