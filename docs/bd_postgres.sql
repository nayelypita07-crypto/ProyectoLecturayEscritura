CREATE TABLE IF NOT EXISTS restaurantes (
    id SERIAL PRIMARY KEY,
    nombre VARCHAR(120) NOT NULL,
    disponible BOOLEAN NOT NULL DEFAULT TRUE,
    capacidad_maxima INT NOT NULL CHECK (capacidad_maxima >= 0),
    pedidos_activos INT NOT NULL DEFAULT 0 CHECK (pedidos_activos >= 0)
);

CREATE TABLE IF NOT EXISTS pedidos (
    id SERIAL PRIMARY KEY,
    producto VARCHAR(120) NOT NULL,
    restaurante_elegido_id INT NULL REFERENCES restaurantes(id),
    restaurante_asignado_id INT NULL REFERENCES restaurantes(id),
    estado VARCHAR(30) NOT NULL, -- Asignado, EnEspera, SinOpciones
    tiempo_estimado DOUBLE PRECISION NOT NULL DEFAULT 0,
    motivo TEXT NOT NULL DEFAULT '',
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Datos iniciales de prueba
INSERT INTO restaurantes (nombre, disponible, capacidad_maxima, pedidos_activos) VALUES
('La Parrilla Express', TRUE, 5, 1),
('Sabores del Norte', TRUE, 4, 0),
('Sazón Urbana', TRUE, 3, 2);