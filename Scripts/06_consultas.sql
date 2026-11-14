-- En Visual, seleccioná y ejecutá un SELECT a la vez. Capturá el comando y su grilla.

-- Captura 1. Sucursales. Deben aparecer Cartago, Heredia y San José.
SELECT codigo, nombre, ubicacion, activa FROM pulperia.sucursales ORDER BY nombre;

-- Captura 2. Búsqueda de clientes. Se espera María Solano (DEMO-001).
SELECT identificacion, nombre, correo, activo
FROM pulperia.clientes WHERE nombre ILIKE '%solano%' ORDER BY nombre;

-- Captura 3. Búsqueda de productos. Se espera CAF-250 con sus atributos JSONB.
SELECT codigo, nombre, atributos, maximo_por_cliente, vigencia_minutos, activo
FROM pulperia.productos WHERE nombre ILIKE '%café%' ORDER BY nombre;

-- Captura 4. Inventario. San José: 10 disponibles y 2 reservados. Heredia: 10 y 0.
SELECT codigo_producto, producto, sucursal, disponible, reservado
FROM pulperia.vw_productos_inventario
WHERE codigo_producto = 'ZAP-MUJ' ORDER BY sucursal;

-- Captura 5. Reservas. Para DEMO-002 se espera COMPRADO y compra_materializada = true.
SELECT cliente, sucursal, producto, cantidad, estado, compra_materializada, reservada_en
FROM pulperia.vw_reservas_clientes WHERE identificacion = 'DEMO-002'
ORDER BY reservada_en DESC, reserva_id DESC;
