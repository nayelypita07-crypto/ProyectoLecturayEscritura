# Protocolo de Prueba de Saturación con k6

## 1. Objetivo

Verificar el comportamiento de la aplicación web **FoodPoint** (`AsignacionPedidos.Web`) bajo concurrencia alta (hasta **1 000 usuarios virtuales simultáneos**) y comprobar empíricamente que el control de capacidad máxima en PostgreSQL (**REQ-03**) no se viola ante condiciones de carrera, comparando el sistema **antes** y **después** de la corrección atómica en `RepositorioPedidosHibrido.cs`.

---

## 2. Herramienta e Instalación (k6)

Se utiliza **[Grafana k6](https://k6.io/)**, herramienta de pruebas de carga basada en scripts JavaScript.

- **Windows (winget):**
  ```powershell
  winget install k6 --source winget
  ```
- **Windows (Chocolatey):**
  ```powershell
  choco install k6
  ```
- **macOS (Homebrew):**
  ```bash
  brew install k6
  ```
- **Verificación de instalación:**
  ```bash
  k6 version
  ```

---

## 3. Preparación del Entorno de Pruebas

1. **Base de datos de prueba en PostgreSQL:** usar una base dedicada a pruebas (no datos productivos).
2. **Reiniciar esquema y datos iniciales:** limpiar las tablas y volver a cargar [docs/bd_postgres.sql](bd_postgres.sql):
   ```sql
   DROP TABLE IF EXISTS pedidos;
   DROP TABLE IF EXISTS restaurantes;
   ```
   Luego ejecutar el contenido completo de `docs/bd_postgres.sql` (y asegurarse de que `pedidos_activos = 0` si se desea partir desde cocinas vacías: `UPDATE restaurantes SET pedidos_activos = 0;`).
3. **MongoDB:** confirmar que el servicio esté activo y que los restaurantes de prueba tengan productos registrados en la colección `catalogos_restaurantes` (por ejemplo `Hamburguesa`, `Papas`, `Pizza`).
4. **Arrancar la aplicación web en modo Release** (para medir rendimiento realista):
   ```powershell
   dotnet run -c Release --project src/AsignacionPedidos/AsignacionPedidos.Web
   ```
   Verificar el puerto HTTPS/HTTP donde escucha la aplicación (por defecto `https://localhost:7049`).

---

## 4. Procedimiento de Ejecución

El script de carga se encuentra en [tests/carga/carga.js](../tests/carga/carga.js) y ejecuta una rampa de 4 minutos:
- `1 min`: rampa de 0 a **200** usuarios virtuales (VUs)
- `2 min`: rampa de 200 a **1 000** VUs
- `1 min`: descenso de 1 000 a **0** VUs

Umbrales configurados: `http_req_failed < 5%` y `p(95) < 3000 ms`.

### Paso A — Corrida ANTES del arreglo de capacidad (evidencia de la condición de carrera)
1. Posicionarse en el commit inmediatamente anterior a la corrección atómica de `RepositorioPedidosHibrido.cs`.
2. Reiniciar PostgreSQL según la Sección 3 y levantar `AsignacionPedidos.Web`.
3. Ejecutar k6 (ajustando `BASE_URL` si la web usa otro puerto):
   ```powershell
   $env:BASE_URL="https://localhost:7049"
   k6 run tests/carga/carga.js
   ```
4. Guardar la salida de consola de k6 y ejecutar las consultas SQL de la Sección 5 para registrar evidencia en la tabla de la Sección 6.

### Paso B — Corrida DESPUÉS del arreglo de capacidad (rama `correcciones-ingeniero`)
1. Cambiar a la rama `correcciones-ingeniero` (con el `UPDATE` atómico condicional `WHERE id = @id AND disponible = TRUE AND pedidos_activos < capacidad_maxima`).
2. Reiniciar PostgreSQL nuevamente desde cero (Sección 3) y levantar `AsignacionPedidos.Web`.
3. Ejecutar exactamente el mismo comando:
   ```powershell
   $env:BASE_URL="https://localhost:7049"
   k6 run tests/carga/carga.js
   ```
4. Guardar la salida de k6 y ejecutar las consultas SQL de la Sección 5 para comparar los resultados.

---

## 5. Consultas SQL de Verificación (PostgreSQL)

Ejecutar estas consultas inmediatamente después de finalizar cada corrida de k6:

### 5.1 Verificación de violaciones de capacidad (debe devolver 0 filas después del arreglo)
```sql
SELECT id, nombre, capacidad_maxima, pedidos_activos,
       (pedidos_activos - capacidad_maxima) AS exceso
FROM restaurantes
WHERE pedidos_activos > capacidad_maxima
ORDER BY id;
```

### 5.2 Conteo de pedidos por estado
```sql
SELECT estado, COUNT(*) AS total_pedidos
FROM pedidos
GROUP BY estado
ORDER BY estado;
```

### 5.3 Estado final por restaurante
```sql
SELECT id, nombre, disponible, pedidos_activos, capacidad_maxima
FROM restaurantes
ORDER BY id;
```

---

## 6. Tabla de Resultados (Completar con Datos Reales)

| Escenario de Prueba | Peticiones/s | p95 (ms) | % Errores (`http_req_failed`) | Pedidos `Asignado` | Pedidos `EnEspera` | Pedidos `SinOpciones` | Violaciones de Capacidad (`pedidos_activos > capacidad_maxima`) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **ANTES del arreglo (sin `UPDATE` atómico)** | | | | | | | |
| **DESPUÉS del arreglo (`UPDATE` atómico)** | | | | | | | |
