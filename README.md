# ProyectoLecturayEscritura — Heurística de Asignación Dinámica de Pedidos (FoodPoint)

**Título:** *Desarrollo de una Heurística de Asignación Dinámica de Pedidos considerando la Disponibilidad, la Carga Operativa, la Capacidad y los Tiempos Estimados de Preparación de Restaurantes Independientes.*  
**Marco metodológico:** Design Science Research (DSR — Johannesson & Perjons), Scrum adaptado, Experimentación Controlada e ISO/IEC 25010.

## Integrantes
- **Lima Ángel** (`ACLima21`)
- **Paredes Gabriel** (`gabopa2405`)
- **Pita Nayeli** (`nayelypita07-crypto` — Líder / Scrum Master)
- **Robles Héctor** (`Robles-Hector`)

---

## Arquitectura del Proyecto (M1–M6 + Simulación Sprint 4)

La solución `.NET 10` ubicada en `src/AsignacionPedidos/AsignacionPedidos.slnx` se divide en cuatro proyectos desacoplados:

| Proyecto | Responsabilidad |
| :--- | :--- |
| `AsignacionPedidos` | Biblioteca núcleo con **M1 (Elegibilidad)**, **M2 (Estimador)**, **M3 (Evaluador multiobjetivo)**, **M4 (Control de capacidad y cola FIFO)**, `AsignadorHeuristico`, `AsignadorFcfs` y el motor de **Simulación Controlada (Sprint 4)** con 5 escenarios reproducibles, 30 semillas y variación ±20 % en tiempo real (CR-3). |
| `AsignacionPedidos.Web` | Aplicación web **ASP.NET Core Razor Pages (FoodPoint)** con **M5 (Configuración dinámica de pesos)**, **M6 (Interfaz web con persistencia híbrida PostgreSQL + MongoDB)**, autenticación por roles, estación de cocina en vivo, cola FIFO persistida en PostgreSQL y vista `/Simulacion`. |
| `AsignacionPedidos.Demo` | Aplicación de consola para demostración rápida y ejecución del benchmark del Sprint 4 (corrida base de 1 semilla y evaluación robusta de 30 semillas con exportación CSV). |
| `AsignacionPedidos.Tests` | Suite de **87 pruebas automáticas en xUnit** (71 pruebas del núcleo M1–M4/FCFS y 16 pruebas del simulador controlado Sprint 4). |

### Persistencia Híbrida (PostgreSQL + MongoDB)
- **PostgreSQL (`Npgsql`)**: almacena datos transaccionales y de estado operativo (esquema en [docs/bd_postgres.sql](docs/bd_postgres.sql)):
  - Tabla `restaurantes`: `id`, `nombre`, `disponible`, `capacidad_maxima`, `pedidos_activos`.
  - Tabla `pedidos`: `id`, `producto`, `restaurante_elegido_id`, `restaurante_asignado_id`, `estado`, `tiempo_estimado`, `motivo`, `fecha_creacion`.
  - Los pedidos en estado `EnEspera` se gestionan en orden FIFO directamente en PostgreSQL y se reevalúan automáticamente al despachar o liberar una comanda (sobreviviendo reinicios de la aplicación).
- **MongoDB (`MongoDB.Driver`)**: almacena catálogos dinámicos, imágenes y política de pesos:
  - Colección `catalogos_restaurantes`: documentos por `restauranteId` con logo y arreglo `productos` (`nombre`, `tiempoPreparacionMin`, `precio`, `imagenBase64`).
  - Colección `configuracion_metodo`: documento `config_global` con `pesoTiempo` ($w_1$) y `pesoCarga` ($w_2$).

---

## Requisitos Previos

- **[.NET 10 SDK](https://dotnet.microsoft.com/)**
- **PostgreSQL** en ejecución (para la aplicación web)
- **MongoDB** en ejecución (para la aplicación web; opcionalmente **MongoDB Compass** para inspeccionar colecciones)
- **Git**

*(Nota: la compilación, las 87 pruebas unitarias `dotnet test` y la simulación por consola `AsignacionPedidos.Demo` funcionan sin necesidad de levantar PostgreSQL ni MongoDB.)*

---

## Cómo Instalar, Compilar y Ejecutar

### 1. Clonar el repositorio y compilar la solución completa
```bash
git clone https://github.com/nayelypita07-crypto/ProyectoLecturayEscritura.git
cd ProyectoLecturayEscritura
dotnet restore src/AsignacionPedidos/AsignacionPedidos.slnx
dotnet build src/AsignacionPedidos/AsignacionPedidos.slnx
```

### 2. Ejecutar las pruebas automáticas (xUnit — 87 pruebas)
```bash
dotnet test src/AsignacionPedidos/AsignacionPedidos.slnx
```

### 3. Ejecutar la simulación del Sprint 4 en consola (1 semilla + 30 semillas ±20 % y exportar CSV)
```bash
dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Demo -- --sprint4 --csv docs/resultados_sprint4.csv --csv-multi docs/resultados_sprint4_30semillas.csv
```
*(Si se ejecuta sin argumentos, corre además la demostración rápida de los Sprints 1 y 2.)*

### 4. Preparar bases de datos y ejecutar la aplicación web (FoodPoint)

1. **Configurar cadenas de conexión:** revisa `src/AsignacionPedidos/AsignacionPedidos.Web/appsettings.json` (o crea `appsettings.Development.json` / variables de entorno para no exponer credenciales locales) configurando `ConnectionStrings:Postgres` y la conexión de MongoDB.
2. **Inicializar PostgreSQL:** crea la base de datos y ejecuta el script [docs/bd_postgres.sql](docs/bd_postgres.sql) para crear las tablas `restaurantes` y `pedidos` con los datos iniciales.
3. **MongoDB:** verifica que el servicio esté activo. Al actualizar productos/imágenes desde `/Restaurante/Menu` o guardar pesos en `/Admin/Index`, se crean y actualizan automáticamente `catalogos_restaurantes` y `configuracion_metodo`.
4. **Levantar la aplicación web:**
   ```bash
   dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Web
   ```
5. **Rutas y cuentas de demostración** *(credenciales únicamente para pruebas locales)*:
   - **`/Login`** — Inicio de sesión con accesos rápidos de demostración:
     - Cliente: `cliente@demo.com` / `Cliente123*`
     - Restaurante: `parrilla@demo.com` o `burger@demo.com` / `Cocina123*`
     - Administrador: `admin@demo.com` / `Admin123*`
   - **`/Cliente/Index`** — Consulta de platos ordenados por puntaje, tiempo estimado, ocupación y confirmación de pedidos.
   - **`/Restaurante/Index`** — Estación de Cocina en Vivo (comandas activas, despacho por ticket y reasignación automática de cola FIFO).
   - **`/Restaurante/Menu`** — Gestión autónoma de disponibilidad, capacidad máxima, tiempos de preparación, precios e imágenes (límite 300 KB).
   - **`/Admin/Index`** — Configuración global de pesos $w_1 / w_2$ del Módulo 5 (Normal 60/40, Hora Pico 20/80, Express 85/15 y control personalizado).
   - **`/Simulacion`** — Panel interactivo del Sprint 4 (30 semillas con ±20 % CR-3, reparto de carga por restaurante, sensibilidad M5 y descarga de CSV).

---

## Documentación y Entregables (`docs/`)

- [docs/Entregable_Metodologia_DSR.docx](docs/Entregable_Metodologia_DSR.docx): Entregable metodológico final completo (Actividad 3 DSR: gobernanza, arquitectura con diagramas, design rationale, ejecución de Sprints 0–4, operación del artefacto y referencias IEEE).
- [docs/Resultados_Sprint4.md](docs/Resultados_Sprint4.md): Informe técnico de la experimentación controlada (30 semillas ±20 % + corrida base de 1 semilla), sensibilidad M5, limitaciones metodológicas y matriz de verificación REQ-01 a REQ-07 / ISO/IEC 25010.
- [docs/resultados_sprint4_30semillas.csv](docs/resultados_sprint4_30semillas.csv) y [docs/resultados_sprint4.csv](docs/resultados_sprint4.csv): Datos tabulares exportados de las simulaciones.
- [docs/bd_postgres.sql](docs/bd_postgres.sql): Script SQL de creación de tablas y datos iniciales en PostgreSQL.

---

## Resumen de Sprints (Scrum)

- **Sprint 0 (completado):** Repositorio GitHub, estructura `src/` y `docs/`, solución `.NET 10` y protección de `main` (`proteger-main`).
- **Sprint 1 (completado):** M1 (Elegibilidad) y M2 (Estimador) con modelos de dominio y pruebas unitarias.
- **Sprint 2 (completado):** M3 (Evaluador), M4 (Capacidad y cola FIFO), línea base `FCFS`, reloj simulable (`IReloj`), SLA, cronómetro y 71 pruebas xUnit (PR #2).
- **Sprint 3 (completado):** M5 (Configuración), M6 (Interfaz web FoodPoint por roles), estación de cocina y persistencia híbrida con PostgreSQL y MongoDB (PR #3 y PR #5).
- **Sprint 4 (completado):** Simulador de eventos discretos (5 escenarios, 30 semillas con ±20 % CR-3), análisis de sensibilidad M5, panel `/Simulacion`, cola FIFO persistida en web, 16 pruebas nuevas (87 en total) y documentación final (PR #4).

---

## Flujo de Trabajo en GitHub

La rama **`main`** está protegida (`proteger-main`): ningún cambio entra directo a `main`. Todo desarrollo se realiza en una rama propia por tarea, se integra a **`develop`** mediante **Pull Request revisado por otro integrante**, y finalmente se promueve a `main` también vía Pull Request verificado.
