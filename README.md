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
| `AsignacionPedidos` | Biblioteca núcleo con **M1 (Elegibilidad)**, **M2 (Estimador)**, **M3 (Evaluador)**, **M4 (Capacidad y cola FIFO)**, `AsignadorHeuristico`, `AsignadorFcfs` y el motor de **Simulación Controlada (Sprint 4)** con soporte multi-semilla (30 réplicas) y variación ±20 % en tiempo real (CR-3). |
| `AsignacionPedidos.Web` | Aplicación web ASP.NET Core Razor Pages con **M5 (Configuración de pesos)**, **M6 (Interfaz)** y vista `/Simulacion` (Sprint 4). |
| `AsignacionPedidos.Demo` | Aplicación de consola para demostración rápida y ejecución de la suite experimental del Sprint 4 (exportación a CSV de 1 semilla y 30 semillas). |
| `AsignacionPedidos.Tests` | Suite de **87 pruebas automáticas en xUnit** (71 de núcleo M1–M4/FCFS y 16 de simulación y métricas Sprint 4). |

---

## Cómo compilar y ejecutar

Requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/).

### 1. Compilar la solución completa
```bash
dotnet build src/AsignacionPedidos/AsignacionPedidos.slnx
```

### 2. Ejecutar todas las pruebas automáticas (xUnit)
```bash
dotnet test src/AsignacionPedidos/AsignacionPedidos.slnx
```

### 3. Ejecutar la simulación del Sprint 4 en consola (1 semilla + 30 semillas ±20 % y exportar CSV)
```bash
dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Demo -- --sprint4 --csv docs/resultados_sprint4.csv --csv-multi docs/resultados_sprint4_30semillas.csv
```

### 4. Levantar la aplicación web
```bash
dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Web
```

---

## Resumen de Sprints

- **Sprint 0 (completado):** Repositorio GitHub, estructura `src/` y `docs/`, solución `.NET` y protección de rama `main` con Pull Requests.
- **Sprint 1 (completado):** M1 (Elegibilidad) y M2 (Estimador) con datos de prueba y pruebas unitarias.
- **Sprint 2 (completado):** M3 (Evaluador), M4 (Capacidad y cola FIFO), regla `FCFS`, métricas `IReloj`/SLA/`Stopwatch` y 71 pruebas xUnit.
- **Sprint 3 (completado):** M5 (Configuración dinámica de pesos), M6 (Interfaz web por roles) y persistencia híbrida con PostgreSQL y MongoDB.
- **Sprint 4 (completado):** Simulador de eventos discretos con 5 escenarios controlados (1 semilla base + 30 semillas con ±20 % de variación CR-3), análisis de sensibilidad de M5, panel web `/Simulacion`, 16 pruebas nuevas (87 en total) y documentación final en [docs/Resultados_Sprint4.md](docs/Resultados_Sprint4.md) y [docs/Entregable_Metodologia_DSR.docx](docs/Entregable_Metodologia_DSR.docx).
