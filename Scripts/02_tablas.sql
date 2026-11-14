BEGIN;

CREATE SCHEMA pulperia;
SET LOCAL search_path = pulperia, pg_catalog;

CREATE TABLE sucursales (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    codigo text NOT NULL UNIQUE CHECK (codigo ~ '^[A-Z0-9-]+$'),
    nombre text NOT NULL CHECK (btrim(nombre) <> ''),
    ubicacion text NOT NULL CHECK (btrim(ubicacion) <> ''),
    activa boolean NOT NULL DEFAULT true
);

CREATE TABLE clientes (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    identificacion text NOT NULL UNIQUE CHECK (identificacion ~ '^[A-Z0-9-]+$'),
    nombre text NOT NULL CHECK (btrim(nombre) <> ''),
    correo text CHECK (correo ~ '^[^[:space:]@]+@[^[:space:]@]+\.[^[:space:]@]+$'),
    activo boolean NOT NULL DEFAULT true
);

CREATE TABLE productos (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    codigo text NOT NULL UNIQUE CHECK (codigo ~ '^[A-Z0-9-]+$'),
    nombre text NOT NULL CHECK (btrim(nombre) <> ''),
    maximo_por_cliente integer NOT NULL CHECK (maximo_por_cliente > 0),
    vigencia_minutos integer NOT NULL CHECK (vigencia_minutos > 0),
    atributos jsonb NOT NULL DEFAULT '{}'::jsonb CHECK (jsonb_typeof(atributos) = 'object'),
    activo boolean NOT NULL DEFAULT true
);

CREATE TABLE inventarios (
    sucursal_id bigint NOT NULL REFERENCES sucursales (id),
    producto_id bigint NOT NULL REFERENCES productos (id),
    disponible bigint NOT NULL DEFAULT 0 CHECK (disponible >= 0),
    reservado bigint NOT NULL DEFAULT 0 CHECK (reservado >= 0),
    PRIMARY KEY (sucursal_id, producto_id)
);

CREATE TABLE ingresos_inventario (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    sucursal_id bigint NOT NULL,
    producto_id bigint NOT NULL,
    cantidad integer NOT NULL CHECK (cantidad > 0),
    ingresado_en timestamptz NOT NULL DEFAULT clock_timestamp(),
    FOREIGN KEY (sucursal_id, producto_id) REFERENCES inventarios (sucursal_id, producto_id)
        DEFERRABLE INITIALLY DEFERRED
);

CREATE TABLE reservas (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    cliente_id bigint NOT NULL REFERENCES clientes (id),
    sucursal_id bigint NOT NULL,
    producto_id bigint NOT NULL,
    cantidad integer NOT NULL CHECK (cantidad > 0),
    estado text NOT NULL DEFAULT 'RESERVADO' CHECK (estado IN ('RESERVADO', 'COMPRADO', 'CANCELADO')),
    reservada_en timestamptz NOT NULL,
    vence_en timestamptz NOT NULL,
    FOREIGN KEY (sucursal_id, producto_id) REFERENCES inventarios (sucursal_id, producto_id),
    CHECK (vence_en > reservada_en)
);

CREATE INDEX reservas_cliente_fecha_idx ON reservas (cliente_id, reservada_en DESC);
CREATE INDEX reservas_pendientes_vencimiento_idx ON reservas (vence_en) WHERE estado = 'RESERVADO';
CREATE INDEX reservas_pendientes_producto_cliente_idx ON reservas (producto_id, cliente_id) WHERE estado = 'RESERVADO';

COMMIT;
