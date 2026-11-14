-- Captura 6. Ejecutá todo el archivo en la misma sesión.
-- Se esperan nueve filas: alta, edición y baja lógica de cada catálogo.
-- ROLLBACK conserva los datos; las secuencias pueden avanzar.
BEGIN;

CREATE TEMP TABLE evidencia_mantenimientos (
    orden integer GENERATED ALWAYS AS IDENTITY,
    modulo text,
    operacion text,
    referencia text,
    dato text,
    activo boolean
) ON COMMIT DROP;

WITH alta AS (
    INSERT INTO pulperia.sucursales (codigo, nombre, ubicacion)
    VALUES ('TMP-SUC', 'Sucursal de prueba', 'Alajuela')
    RETURNING codigo, ubicacion, activa
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Sucursal', 'Alta', codigo, ubicacion, activa FROM alta;

WITH edicion AS (
    UPDATE pulperia.sucursales SET ubicacion = 'Alajuela Centro'
    WHERE codigo = 'TMP-SUC' RETURNING codigo, ubicacion, activa
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Sucursal', 'Edición', codigo, ubicacion, activa FROM edicion;

WITH baja AS (
    UPDATE pulperia.sucursales SET activa = false
    WHERE codigo = 'TMP-SUC' RETURNING codigo, ubicacion, activa
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Sucursal', 'Baja lógica', codigo, ubicacion, activa FROM baja;

WITH alta AS (
    INSERT INTO pulperia.clientes (identificacion, nombre, correo)
    VALUES ('TMP-CLI', 'Cliente de prueba', 'prueba@example.test')
    RETURNING identificacion, correo, activo
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Cliente', 'Alta', identificacion, correo, activo FROM alta;

WITH edicion AS (
    UPDATE pulperia.clientes SET correo = 'editado@example.test'
    WHERE identificacion = 'TMP-CLI' RETURNING identificacion, correo, activo
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Cliente', 'Edición', identificacion, correo, activo FROM edicion;

WITH baja AS (
    UPDATE pulperia.clientes SET activo = false
    WHERE identificacion = 'TMP-CLI' RETURNING identificacion, correo, activo
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Cliente', 'Baja lógica', identificacion, correo, activo FROM baja;

WITH alta AS (
    INSERT INTO pulperia.productos (codigo, nombre, maximo_por_cliente, vigencia_minutos, atributos)
    VALUES ('TMP-PRO', 'Producto de prueba', 2, 60, '{"color": "azul"}')
    RETURNING codigo, atributos, activo
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Producto', 'Alta', codigo, atributos::text, activo FROM alta;

WITH edicion AS (
    UPDATE pulperia.productos SET atributos = '{"color": "verde", "talla": 40}'
    WHERE codigo = 'TMP-PRO' RETURNING codigo, atributos, activo
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Producto', 'Edición', codigo, atributos::text, activo FROM edicion;

WITH baja AS (
    UPDATE pulperia.productos SET activo = false
    WHERE codigo = 'TMP-PRO' RETURNING codigo, atributos, activo
)
INSERT INTO evidencia_mantenimientos (modulo, operacion, referencia, dato, activo)
SELECT 'Producto', 'Baja lógica', codigo, atributos::text, activo FROM baja;

SELECT modulo, operacion, referencia, dato, activo
FROM evidencia_mantenimientos ORDER BY orden;

ROLLBACK;
