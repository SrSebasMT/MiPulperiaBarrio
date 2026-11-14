-- Ejecutar después de 05 en una base con los datos iniciales de demostración.
-- Ejecutá todo el archivo en la misma sesión. Capturá las dos grillas de resultados.
BEGIN;
SET LOCAL search_path = pulperia, pg_catalog;

-- Captura 7. Datos cargados. Se esperan 3, 3, 4, 6, 6 y 3 filas.
SELECT 'sucursales' AS tabla, count(*) AS filas FROM sucursales
UNION ALL SELECT 'clientes', count(*) FROM clientes
UNION ALL SELECT 'productos', count(*) FROM productos
UNION ALL SELECT 'inventarios', count(*) FROM inventarios
UNION ALL SELECT 'ingresos_inventario', count(*) FROM ingresos_inventario
UNION ALL SELECT 'reservas', count(*) FROM reservas;

CREATE TEMP TABLE evidencia_pruebas (
    orden integer GENERATED ALWAYS AS IDENTITY,
    prueba text,
    sqlstate text,
    resultado text
) ON COMMIT DROP;

CREATE FUNCTION pg_temp.esperar_error(caso text, comando text, codigo text, mensaje text DEFAULT NULL)
RETURNS void LANGUAGE plpgsql AS $$
BEGIN
    EXECUTE comando;
    RAISE EXCEPTION USING ERRCODE = 'P0004', MESSAGE = 'La operación debió fallar: ' || caso;
EXCEPTION WHEN OTHERS THEN
    IF SQLSTATE <> codigo OR (mensaje IS NOT NULL AND position(mensaje IN SQLERRM) = 0) THEN
        RAISE;
    END IF;
    RAISE NOTICE 'OK % [%]', caso, SQLSTATE;
    INSERT INTO pg_temp.evidencia_pruebas (prueba, sqlstate, resultado)
    VALUES (caso, SQLSTATE, 'Rechazado según lo esperado');
END;
$$;

DO $$
DECLARE
    sj bigint := (SELECT id FROM sucursales WHERE codigo = 'SJ-CEN');
    heredia bigint := (SELECT id FROM sucursales WHERE codigo = 'HER-CEN');
    zapatos bigint := (SELECT id FROM productos WHERE codigo = 'ZAP-MUJ');
    maria bigint := (SELECT id FROM clientes WHERE identificacion = 'DEMO-001');
    id_compra bigint := (SELECT id FROM reservas WHERE estado = 'COMPRADO' LIMIT 1);
    id_reserva bigint := (SELECT id FROM reservas WHERE cliente_id = maria LIMIT 1);
BEGIN
    PERFORM pg_temp.esperar_error('codigo repetido',
        $q$UPDATE productos SET codigo = 'ZAP-MUJ' WHERE codigo = 'CAF-250'$q$, '23505');
    PERFORM pg_temp.esperar_error('nombre obligatorio',
        $q$UPDATE clientes SET nombre = NULL WHERE identificacion = 'DEMO-001'$q$, '23502');
    PERFORM pg_temp.esperar_error('JSON debe ser objeto',
        $q$UPDATE productos SET atributos = '[]' WHERE codigo = 'ZAP-MUJ'$q$, '23514');
    PERFORM pg_temp.esperar_error('limite positivo',
        $q$UPDATE productos SET maximo_por_cliente = 0 WHERE codigo = 'ZAP-MUJ'$q$, '23514');
    PERFORM pg_temp.esperar_error('sucursal inexistente',
        format('INSERT INTO ingresos_inventario (sucursal_id, producto_id, cantidad) VALUES (-1, %s, 1)', zapatos), '23503');
    PERFORM pg_temp.esperar_error('edicion de ingresos', 'UPDATE ingresos_inventario SET cantidad = 1', 'P0001', 'directo no permitido');
    PERFORM pg_temp.esperar_error('borrado de ingresos', 'DELETE FROM ingresos_inventario', 'P0001', 'directo no permitido');
    PERFORM pg_temp.esperar_error('edicion directa de existencias', 'UPDATE inventarios SET disponible = 99', 'P0001', 'directo no permitido');
    PERFORM pg_temp.esperar_error('borrado de reservas', 'DELETE FROM reservas', 'P0001', 'directo no permitido');
    PERFORM pg_temp.esperar_error('vaciado de reservas', 'TRUNCATE reservas', 'P0001', 'directo no permitido');
    PERFORM pg_temp.esperar_error('edicion de cantidad reservada',
        format('UPDATE reservas SET cantidad = 1 WHERE id = %s', id_reserva), 'P0001', 'Solo se puede cerrar');
    PERFORM pg_temp.esperar_error('reapertura de compra',
        format('UPDATE reservas SET estado = ''RESERVADO'' WHERE id = %s', id_compra), 'P0001', 'Solo se puede cerrar');
    PERFORM pg_temp.esperar_error('cancelacion anticipada',
        format('UPDATE reservas SET estado = ''CANCELADO'' WHERE id = %s', id_reserva), 'P0001', 'requiere una reserva vencida');
    PERFORM pg_temp.esperar_error('limite acumulado en varias sucursales',
        format('INSERT INTO reservas (cliente_id, sucursal_id, producto_id, cantidad) VALUES (%s, %s, %s, 2)', maria, heredia, zapatos),
        'P0001', 'supera el máximo');
    UPDATE productos SET maximo_por_cliente = 20 WHERE id = zapatos;
    PERFORM pg_temp.esperar_error('existencia insuficiente',
        format('INSERT INTO reservas (cliente_id, sucursal_id, producto_id, cantidad) VALUES (%s, %s, %s, 11)', maria, sj, zapatos),
        'P0001', 'Inventario disponible insuficiente');

    IF NOT EXISTS (SELECT 1 FROM vw_productos_inventario
        WHERE producto_id = zapatos AND sucursal_id = sj AND disponible = 10 AND reservado = 2)
       OR NOT EXISTS (SELECT 1 FROM vw_reservas_clientes WHERE reserva_id = id_compra AND compra_materializada) THEN
        RAISE EXCEPTION 'Las vistas no reflejan los movimientos esperados';
    END IF;
    RAISE NOTICE 'OK vistas de inventario y reservas';
    INSERT INTO pg_temp.evidencia_pruebas (prueba, resultado)
    VALUES ('Vistas de inventario y reservas', 'Saldos y estado de compra correctos');

    INSERT INTO ingresos_inventario (sucursal_id, producto_id, cantidad) VALUES (sj, zapatos, 5);
    IF NOT EXISTS (SELECT 1 FROM inventarios WHERE sucursal_id = sj AND producto_id = zapatos AND disponible = 15) THEN
        RAISE EXCEPTION 'El ingreso debió incrementar el disponible a 15';
    END IF;
    RAISE NOTICE 'OK ingreso de 5 unidades (10 -> 15)';
    INSERT INTO pg_temp.evidencia_pruebas (prueba, resultado)
    VALUES ('Ingreso de 5 unidades', 'Disponible: 10 a 15');
END;
$$;

-- Captura 8. Restricciones, disparadores y casos de éxito.
SELECT prueba, COALESCE(sqlstate, '—') AS sqlstate, resultado
FROM pg_temp.evidencia_pruebas ORDER BY orden;

ROLLBACK;
