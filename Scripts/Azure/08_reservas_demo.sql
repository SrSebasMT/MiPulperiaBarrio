-- Ejecutar completo como user_06 en advanced_programming despues del script 07.
BEGIN;

DO $validar$
BEGIN
    IF current_database() <> 'advanced_programming' OR current_user <> 'user_06' THEN
        RAISE EXCEPTION 'Use la base advanced_programming con el usuario user_06';
    END IF;
END;
$validar$;

-- La duracion inicial de 15 segundos se aplica a todos los productos.
ALTER TABLE user_06.productos
    ADD COLUMN IF NOT EXISTS vigencia_segundos integer NOT NULL DEFAULT 15 CHECK (vigencia_segundos >= 1),
    ALTER COLUMN vigencia_minutos SET DEFAULT 1;

CREATE OR REPLACE VIEW user_06.vw_productos_inventario AS
SELECT p.id AS producto_id, p.codigo AS codigo_producto, p.nombre AS producto,
       p.atributos, p.maximo_por_cliente, p.vigencia_minutos, p.activo AS producto_activo,
       s.id AS sucursal_id, s.codigo AS codigo_sucursal, s.nombre AS sucursal,
       s.ubicacion, s.activa AS sucursal_activa,
       COALESCE(i.disponible, 0) AS disponible, COALESCE(i.reservado, 0) AS reservado,
       p.existencia_minima, p.vigencia_segundos
FROM user_06.productos AS p
LEFT JOIN user_06.inventarios AS i ON i.producto_id = p.id
LEFT JOIN user_06.sucursales AS s ON s.id = i.sucursal_id;

CREATE OR REPLACE FUNCTION user_06.registrar_reserva() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, user_06, pg_temp AS $registro$
DECLARE
    regla productos%ROWTYPE;
BEGIN
    IF NEW.estado IS DISTINCT FROM 'RESERVADO' OR NEW.cantidad <= 0 THEN
        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'La reserva debe iniciar en RESERVADO con cantidad positiva';
    END IF;

    -- Serializa las reservas del mismo producto entre sucursales.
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
    NEW.vence_en := NEW.reservada_en + make_interval(secs => regla.vigencia_segundos);
    RETURN NEW;
END;
$registro$;

CREATE OR REPLACE FUNCTION user_06.bloqueo_reservas_cliente(p_cliente bigint)
RETURNS timestamptz
LANGUAGE sql STABLE SET search_path = pg_catalog, user_06, pg_temp AS $bloqueo$
    WITH ultima_compra AS (
        SELECT max(COALESCE(cerrada_en, reservada_en)) AS fecha
        FROM reservas
        WHERE cliente_id = p_cliente AND estado = 'COMPRADO'
    )
    SELECT max(r.vence_en) + interval '5 minutes'
    FROM reservas r CROSS JOIN ultima_compra c
    WHERE r.cliente_id = p_cliente AND r.estado = 'CANCELADO'
      AND r.vence_en > statement_timestamp() - interval '24 hours'
      AND (c.fecha IS NULL OR r.vence_en > c.fecha)
    HAVING count(*) >= 3 AND max(r.vence_en) + interval '5 minutes' > statement_timestamp();
$bloqueo$;

COMMIT;
