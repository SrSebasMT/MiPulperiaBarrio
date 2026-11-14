BEGIN;

CREATE VIEW pulperia.vw_productos_inventario AS
SELECT p.id AS producto_id, p.codigo AS codigo_producto, p.nombre AS producto,
       p.atributos, p.maximo_por_cliente, p.vigencia_minutos, p.activo AS producto_activo,
       s.id AS sucursal_id, s.codigo AS codigo_sucursal, s.nombre AS sucursal,
       s.ubicacion, s.activa AS sucursal_activa,
       COALESCE(i.disponible, 0) AS disponible, COALESCE(i.reservado, 0) AS reservado
FROM pulperia.productos AS p
LEFT JOIN pulperia.inventarios AS i ON i.producto_id = p.id
LEFT JOIN pulperia.sucursales AS s ON s.id = i.sucursal_id;

CREATE VIEW pulperia.vw_reservas_clientes AS
SELECT r.id AS reserva_id, c.id AS cliente_id, c.identificacion, c.nombre AS cliente,
       s.id AS sucursal_id, s.nombre AS sucursal,
       p.id AS producto_id, p.codigo AS codigo_producto, p.nombre AS producto,
       r.cantidad, r.reservada_en, r.vence_en, r.estado,
       r.estado = 'COMPRADO' AS compra_materializada
FROM pulperia.reservas AS r
JOIN pulperia.clientes AS c ON c.id = r.cliente_id
JOIN pulperia.sucursales AS s ON s.id = r.sucursal_id
JOIN pulperia.productos AS p ON p.id = r.producto_id;

COMMIT;
