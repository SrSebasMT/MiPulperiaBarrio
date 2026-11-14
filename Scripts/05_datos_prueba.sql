-- Datos ficticios. Ejecutar solo una vez sobre el esquema vacío.
BEGIN;
SET LOCAL search_path = pulperia, pg_catalog;

INSERT INTO sucursales (codigo, nombre, ubicacion) VALUES
    ('SJ-CEN', 'San José Centro', 'San José'),
    ('HER-CEN', 'Heredia Centro', 'Heredia'),
    ('CAR-ORI', 'Cartago Oriental', 'Cartago');

INSERT INTO clientes (identificacion, nombre, correo) VALUES
    ('DEMO-001', 'María Solano', 'maria@example.test'),
    ('DEMO-002', 'Andrés Rojas', 'andres@example.test'),
    ('DEMO-003', 'Laura Mora', 'laura@example.test');

INSERT INTO productos (codigo, nombre, maximo_por_cliente, vigencia_minutos, atributos) VALUES
    ('ZAP-MUJ', 'Zapatos de mujer', 3, 2880, '{"talla": 37, "color": "negro", "material": "cuero"}'),
    ('CRO-NIN', 'Chancletas tipo crocs de niño', 1, 360, '{"talla": 30, "color": "azul"}'),
    ('CAF-250', 'Café molido 250 g', 5, 1440, '{"peso_g": 250, "tueste": "medio"}'),
    ('TZA-CER', 'Taza de cerámica', 2, 720, '{"capacidad_ml": 300, "color": "blanco"}');

INSERT INTO ingresos_inventario (sucursal_id, producto_id, cantidad)
SELECT s.id, p.id, v.cantidad
FROM (VALUES ('SJ-CEN', 'ZAP-MUJ', 12), ('SJ-CEN', 'CRO-NIN', 8),
             ('HER-CEN', 'ZAP-MUJ', 10), ('HER-CEN', 'CAF-250', 25),
             ('CAR-ORI', 'CAF-250', 15), ('CAR-ORI', 'TZA-CER', 6))
     AS v(sucursal, producto, cantidad)
JOIN sucursales AS s ON s.codigo = v.sucursal
JOIN productos AS p ON p.codigo = v.producto;

INSERT INTO reservas (cliente_id, sucursal_id, producto_id, cantidad)
SELECT c.id, s.id, p.id, v.cantidad
FROM (VALUES ('DEMO-001', 'SJ-CEN', 'ZAP-MUJ', 2),
             ('DEMO-002', 'SJ-CEN', 'CRO-NIN', 1),
             ('DEMO-003', 'HER-CEN', 'CAF-250', 3))
     AS v(cliente, sucursal, producto, cantidad)
JOIN clientes AS c ON c.identificacion = v.cliente
JOIN sucursales AS s ON s.codigo = v.sucursal
JOIN productos AS p ON p.codigo = v.producto;

UPDATE reservas AS r SET estado = 'COMPRADO'
FROM clientes AS c WHERE r.cliente_id = c.id AND c.identificacion = 'DEMO-002';

COMMIT;
