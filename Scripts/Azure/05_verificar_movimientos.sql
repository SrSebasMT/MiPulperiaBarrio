-- Ejecutar en advanced_programming para ver el resultado de las pruebas hechas en la aplicación.
-- Reemplazar DEMO-001 o ZAP-MUJ por el cliente o el producto usado en la prueba.
BEGIN READ ONLY;

-- Historial del cliente, de la reserva más reciente a la más antigua.
SELECT reserva_id, cliente, sucursal, producto, cantidad, estado, compra_materializada,
       reservada_en, vence_en
FROM user_06.vw_reservas_clientes
WHERE identificacion = 'DEMO-001'
ORDER BY reservada_en DESC, reserva_id DESC;

-- Existencias del producto por sucursal. Comparar antes y después de cada operación.
SELECT codigo_producto, producto, sucursal, disponible, reservado
FROM user_06.vw_productos_inventario
WHERE codigo_producto = 'ZAP-MUJ'
ORDER BY sucursal, sucursal_id;

-- Últimos ingresos registrados para el producto.
SELECT i.id, s.nombre AS sucursal, p.nombre AS producto, i.cantidad, i.ingresado_en
FROM user_06.ingresos_inventario i
JOIN user_06.sucursales s ON s.id = i.sucursal_id
JOIN user_06.productos p ON p.id = i.producto_id
WHERE p.codigo = 'ZAP-MUJ'
ORDER BY i.ingresado_en DESC, i.id DESC
LIMIT 10;

-- Cantidad de reservas vencidas que el proceso automático aún debe recoger.
SELECT count(*) AS vencidas_pendientes
FROM user_06.reservas
WHERE estado = 'RESERVADO' AND vence_en <= statement_timestamp();

COMMIT;
