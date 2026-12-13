# ProyectoLecturayEscritura

Proyecto de Desarrollo para la Materia de Lectura y Escritura.  
**Heurística de asignación dinámica de pedidos para restaurantes independientes** bajo el marco metodológico **Design Science Research (DSR)**, **Scrum** y el estándar de calidad **ISO/IEC 25010**.

## Integrantes
- Lima Ángel
- Paredes Gabriel
- Pita Nayeli
- Robles Héctor

---

## Arquitectura del Artefacto (M1–M6 + Simulación)

La solución `.NET 10` ubicada en `src/AsignacionPedidos/AsignacionPedidos.slnx` se organiza en 4 proyectos:

| Proyecto | Responsabilidad |
| :--- | :--- |
| `AsignacionPedidos` | Biblioteca núcleo con **M1 (Elegibilidad)**, **M2 (Estimador)**, **M3 (Evaluador)**, **M4 (Capacidad y cola FIFO)**, `AsignadorHeuristico`, `AsignadorFcfs` y el motor de **Simulación Controlada (Sprint 4)**. |
| `AsignacionPedidos.Web` | Aplicación web ASP.NET Core Razor Pages con **M5 (Configuración de pesos)**, **M6 (Interfaz)** y vistas por rol: `/Index` (Cliente), `/Restaurante` (Cocinas), `/Admin` (M5) y `/Simulacion` (Sprint 4). |
| `AsignacionPedidos.Demo` | Aplicación de consola para demostración rápida y ejecución de la suite experimental del Sprint 4 (con exportación a CSV). |
| `AsignacionPedidos.Tests` | Suite de **82 pruebas automáticas en xUnit** (71 de núcleo M1–M4/FCFS y 11 de simulación y métricas Sprint 4). |

---

## Cómo compilar y ejecutar

Requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/) (o compatible).

### 1. Compilar la solución completa
```bash
dotnet build src/AsignacionPedidos/AsignacionPedidos.slnx
```

### 2. Ejecutar todas las pruebas automáticas (xUnit)
```bash
dotnet test src/AsignacionPedidos/AsignacionPedidos.slnx
```

### 3. Ejecutar la simulación del Sprint 4 en consola (y exportar CSV)
```bash
dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Demo -- --sprint4 --csv docs/resultados_sprint4.csv
```
*(Si se ejecuta sin argumentos, corre tanto la demo rápida de Sprints 1–2 como el reporte completo del Sprint 4.)*

### 4. Levantar la aplicación web (M5, M6 y panel de Simulación)
```bash
dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Web
```
Rutas principales:
- `/` — Vista **Cliente** (consulta de opciones ordenadas y confirmación de pedidos)
- `/Restaurante` — Vista **Restaurante** (gestión de disponibilidad, capacidad, tiempos y liberación de pedidos)
- `/Admin` — Vista **Administración (M5)** (configuración dinámica de pesos $w_1 / w_2$)
- `/Simulacion` — Vista **Simulación (Sprint 4)** (comparación Heurística vs FCFS, reparto de carga y descarga CSV)

---

## Resumen de Sprints

- **Sprint 0:** Repositorio GitHub, estructura `src/` y `docs/`, solución `.NET` y reglas de Pull Request.
- **Sprint 1:** M1 (Elegibilidad) y M2 (Estimador) con datos de prueba y pruebas unitarias.
- **Sprint 2:** M3 (Evaluador), M4 (Capacidad y cola FIFO), regla `FCFS`, métricas `IReloj`/SLA/`Stopwatch` y 71 pruebas xUnit.
- **Sprint 3:** M5 (Configuración dinámica de pesos), M6 (Interfaz) y aplicación web por roles.
- **Sprint 4:** Simulador de eventos discretos con 5 escenarios controlados, análisis de sensibilidad de M5, panel web `/Simulacion`, 11 pruebas nuevas (82 en total) y documentación final en [docs/Resultados_Sprint4.md](docs/Resultados_Sprint4.md).
