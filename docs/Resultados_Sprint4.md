# Sprint 4 — Experimentación Controlada, Evaluación Empírica y Documentación Final

**Proyecto:** Heurística de Asignación Dinámica de Pedidos para Restaurantes Independientes  
**Marco metodológico:** Design Science Research (Johannesson & Perjons) + Scrum  
**Estándar de calidad:** ISO/IEC 25010  
**Integrantes:** Lima Ángel, Paredes Gabriel, Pita Nayeli, Robles Héctor

---

## 1. Diseño de la Experimentación Controlada

Para validar el artefacto frente al método base de comparación (**FCFS — First-Come, First-Served**), se construyó un **simulador de eventos discretos** (`SimuladorExperimentos`, `RelojSimulado` y `EscenariosSimulacion`) dentro de la biblioteca `AsignacionPedidos`.

### Condiciones de equidad experimental
- Ambos métodos (**Heurística Multiobjetivo** y **FCFS**) se ejecutan sobre **clones idénticos** de los mismos restaurantes (capacidades, catálogos y tiempos base de preparación) y la misma secuencia temporal de llegada de pedidos.
- Cada escenario emplea una **semilla determinista fija**, garantizando reproducibilidad exacta.
- Al asignarse un pedido en el minuto $t$ con tiempo estimado $d$, el simulador programa automáticamente un evento de liberación de cocina en $t + d$, invocando `LiberarYReasignar` para procesar la cola FIFO y registrar esperas reales en cola (`TiempoEsperaEnColaMin`).
- Ambos motores respetan la elección explícita del cliente (`RestauranteElegidoId`) y la restricción fija de capacidad (`CapacidadMaxima`, REQ-03).

### Catálogo de escenarios simulados

| Código | Escenario | Restaurantes | Pedidos | Semilla | Propósito experimental |
| :--- | :--- | :---: | :---: | :---: | :--- |
| **E1** | Demanda Baja / Normal | 4 (cap. 4–5) | 30 | 101 | Operación diaria sin saturación; valida tiempos y reparto base. |
| **E2** | Hora Pico / Alta Demanda | 5 (cap. 3–5) | 120 | 202 | Alta tasa de llegadas (~1,2 ped/min); evalúa congestión, colas y SLA. |
| **E3** | Capacidades Asimétricas (Cuello de Botella) | 4 (cap. 2, 2, 6, 6) | 80 | 303 | Locales pequeños primero en orden de ID; mide prevención de cuellos de botella. |
| **E4** | Preferencia Mixta y Combos | 5 (cap. 3–5) | 100 | 404 | 35% con restaurante elegido por cliente y 30% combos multiprodcuto; valida trade-off §3. |
| **E5** | Estrés y Escalabilidad (ISO/IEC 25010) | 10 (cap. 3–7) | 500 | 505 | Carga intensiva (~4,5 ped/min); evalúa desempeño computacional y estabilidad. |

### Métricas evaluadas (§4.1)
1. **Tiempo promedio de espera en cola** (`min`) y **tiempo total promedio** (`espera + preparación`, `min`).
2. **Porcentaje de pedidos atendidos dentro del tiempo comprometido (SLA)** (`DentroDelSLA`).
3. **Reparto de la carga entre restaurantes:** desviación estándar de la ocupación promedio temporal (`Desv. Carga %`, menor = más equilibrado) y brecha entre el restaurante más y menos cargado (`Brecha Máx–Mín %`).
4. **Tiempo de ejecución del motor:** promedio por decisión (`µs`) y tiempo total acumulado (`ms`), medido con `Stopwatch` (eficiencia de desempeño ISO/IEC 25010).
5. **Invariante de capacidad (REQ-03):** conteo de violaciones de `CapacidadMaxima` en cada instante (objetivo estricto: `0`).

---

## 2. Resultados Comparativos: Heurística (60/40) vs FCFS

Datos generados con `dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Demo -- --sprint4 --csv docs/resultados_sprint4.csv` (archivo exportado en [resultados_sprint4.csv](resultados_sprint4.csv)).

| Esc. | Método | Asig. | Encolados | Espera Prom. (min) | Prep. Prom. (min) | Total Prom. (min) | Cumpl. SLA (%) | Desv. Carga (%) | Brecha Máx–Mín (%) | CPU Prom. (µs) | Total CPU (ms) | Viol. Cap. |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **E1** | FCFS | 30 | 0 | 0,00 | 12,74 | 12,74 | 100,0% | 27,0% | 71,4% | 5,47 | 0,16 | 0 |
| **E1** | **Heurística (60/40)** | 30 | 0 | 0,00 | **10,32** | **10,32** | 100,0% | **5,8%** | **14,7%** | 22,21 | 0,67 | 0 |
| **E2** | FCFS | 120 | 66 | 1,47 | 13,15 | 14,62 | 74,2% | 7,2% | 22,3% | 3,36 | 0,63 | 0 |
| **E2** | **Heurística (60/40)** | 120 | **59** | **1,02** | **12,70** | **13,71** | **81,7%** | **3,7%** | **9,9%** | 10,88 | 1,95 | 0 |
| **E3** | FCFS | 80 | 0 | 0,00 | 14,10 | 14,10 | 72,5% | 15,3% | 38,2% | 2,96 | 0,24 | 0 |
| **E3** | **Heurística (60/40)** | 80 | 0 | 0,00 | **13,48** | **13,48** | **90,0%** | **11,6%** | **30,1%** | 6,75 | 0,54 | 0 |
| **E4** | FCFS | 100 | 37 | 0,96 | 18,00 | 18,96 | 74,0% | 8,5% | 24,6% | 5,78 | 0,79 | 0 |
| **E4** | **Heurística (60/40)** | 100 | **36** | **0,85** | 18,02 | **18,87** | 72,0% | **3,3%** | **9,7%** | 13,47 | 1,83 | 0 |
| **E5** | FCFS | 500 | 424 | 14,67 | 17,95 | 32,62 | 25,2% | 3,2% | 10,3% | 5,69 | 5,26 | 0 |
| **E5** | **Heurística (60/40)** | 500 | **400** | **13,01** | **17,65** | **30,66** | **32,6%** | **1,7%** | **5,9%** | 11,07 | 9,97 | 0 |

### Resumen de mejoras de la Heurística frente a FCFS

| Escenario | Δ Espera en Cola | Δ Tiempo Total | Δ Cumplimiento SLA | Reducción Desv. Carga |
| :--- | :---: | :---: | :---: | :---: |
| **E1 — Demanda Baja** | 0,00 min | **−2,42 min (−19,0%)** | 0,0 pp (ambos 100%) | **−78,6%** |
| **E2 — Hora Pico** | **−0,45 min (−30,6%)** | **−0,91 min (−6,2%)** | **+7,5 pp** | **−49,1%** |
| **E3 — Capacidades Asimétricas** | 0,00 min | **−0,62 min (−4,4%)** | **+17,5 pp** | **−23,7%** |
| **E4 — Preferencia Mixta y Combos** | **−0,11 min (−11,5%)** | **−0,10 min (−0,5%)** | −2,0 pp *(trade-off §3)* | **−61,0%** |
| **E5 — Estrés (500 pedidos)** | **−1,67 min (−11,4%)** | **−1,96 min (−6,0%)** | **+7,4 pp** | **−46,1%** |

### Detalle del reparto de carga en E3 (Capacidades Asimétricas)

| Restaurante | Capacidad | FCFS: Pedidos | FCFS: Carga Prom. | Heurística: Pedidos | Heurística: Carga Prom. |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Local Pequeño A | 2 | 15 | 86,4% | 15 | 87,3% |
| Local Pequeño B | 2 | 12 | 82,9% | 13 | 79,8% |
| Cocina Amplia C | 6 | 32 | 79,9% | 29 | 66,5% |
| Cocina Amplia D | 6 | 21 | 48,2% | 23 | 57,2% |

---

## 3. Análisis de Sensibilidad de Pesos (Módulo 5 / REQ-06)

Sobre el escenario **E2 (Hora Pico, 120 pedidos)** se evaluaron los tres perfiles operativos configurables desde el Módulo 5 sin modificar una sola línea de código:

| Perfil Operativo | Pesos ($w_1 / w_2$) | Encolados | Espera Prom. (min) | Prep. Prom. (min) | Total Prom. (min) | Cumpl. SLA (%) | Desv. Carga (%) | Brecha Máx–Mín (%) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Modo Normal** | 0,60 / 0,40 | **59** | **1,02** | **12,70** | **13,71** | **81,7%** | 3,7% | 9,9% |
| **Modo Hora Pico** | 0,20 / 0,80 | 66 | 1,10 | 12,72 | 13,82 | 79,2% | **2,7%** | **7,2%** |
| **Modo Express** | 0,85 / 0,15 | 65 | 1,08 | 12,75 | 13,83 | 80,8% | 4,3% | 10,9% |

**Interpretación:**
- **Modo Normal (60/40)** ofrece el mejor punto de equilibrio general en hora pico (mayor SLA con 81,7% y menor tiempo total promedio).
- **Modo Hora Pico (20/80)** reduce la desviación estándar de carga al mínimo (**2,7%**, brecha de 7,2%), confirmando que aumentar $w_2$ protege eficazmente cocinas saturadas.
- **Modo Express (85/15)** prioriza restaurantes con menor tiempo base, produciendo una dispersión de carga mayor (4,3%), como es esperable en teoría multiobjetivo.

---

## 4. Hallazgos Principales y Validación del Artefacto

1. **Equilibrio de carga consistente en todos los escenarios:** La heurística redujo la desviación estándar de ocupación entre **−23,7% y −78,6%** respecto a FCFS en los 5 escenarios, evitando que los restaurantes con menor ID absorban toda la demanda inicial.
2. **Mayor cumplimiento de SLA bajo congestión y asimetría:** En hora pico (E2), estrés masivo (E5) y capacidades asimétricas (E3), el cumplimiento del tiempo comprometido mejoró entre **+7,4 y +17,5 puntos porcentuales**, reduciendo tanto la espera en cola como el tiempo total promedio.
3. **Confirmación empírica del trade-off de diseño (§3):** En E4 (35% de clientes con restaurante elegido explícitamente), respetar al 100% la preferencia del cliente restringe el margen de optimización de SLA (−2,0 pp respecto a FCFS en esa semilla), pero la heurística igualmente logró **−61,0%** menos desequilibrio de carga y menor espera promedio.
4. **Eficiencia de desempeño (ISO/IEC 25010):** Aunque la heurística evalúa normalización y puntaje multiobjetivo, su tiempo promedio de decisión se mantuvo entre **6,7 y 22,2 microsegundos**, completando **500 pedidos en menos de 10 ms acumulados**, completamente imperceptible en una aplicación web en tiempo real.
5. **Cumplimiento estricto de capacidad (REQ-03):** Se registraron **0 violaciones de `CapacidadMaxima`** en todas las simulaciones y las **82 pruebas automáticas xUnit** pasan al 100%.

---

## 5. Verificación de Requerimientos y Calidad (ISO/IEC 25010)

| Código | Descripción | Módulo(s) | Evidencia de Verificación | Estado |
| :--- | :--- | :---: | :--- | :---: |
| **REQ-01** | Filtrar restaurantes elegibles (disponibles y con todos los productos). | M1 | `ModuloElegibilidad` + pruebas `M1_*` en `PruebasMetodo.cs`. | Cumplido |
| **REQ-02** | Puntaje multiobjetivo y recomendación ordenada respetando elección del cliente. | M2, M3, M4 | `ModuloEvaluador`, `AsignadorHeuristico.Recomendar` + pruebas `M3_*`, `M4_Respeta*` y E4. | Cumplido |
| **REQ-03** | No superar la capacidad máxima y gestionar cola de espera FIFO con reasignación. | M4 | `ModuloCapacidad`, `LiberarYReasignar` + 0 violaciones en E1–E5. | Cumplido |
| **REQ-04** | Estimar tiempo de preparación según productos y carga vigente. | M2 | `ModuloEstimador.EstimarTiempo` + pruebas `M2_*`. | Cumplido |
| **REQ-05** | Decisión incremental heurística (sin programación entera). | M3 | Evaluación $O(R)$ por pedido (~11 µs promedio en E5). | Cumplido |
| **REQ-06** | Parámetros y pesos configurables sin tocar el código. | M5 | `ConfiguracionHeuristica`, `ModuloConfiguracion`, vista `/Admin` y análisis de sensibilidad. | Cumplido |
| **REQ-07** | Usar solo datos declarados por cada restaurante y entregar asignación + tiempo estimado. | M1, M2, M6 | `ModuloInterfaz`, vistas `/Index` y `/Restaurante`, `Resultado`. | Cumplido |
| **ISO 25010** | Eficiencia de desempeño, mantenibilidad y adecuación funcional. | M1–M6 + Sim. | Arquitectura desacoplada, < 10 ms en 500 pedidos, 82/82 tests xUnit. | Cumplido |

---

## 6. Sección 5 del Entregable — Operación del Artefacto en su Entorno de Práctica (Completada)

> *Texto listo para incorporar en la Sección 5 del entregable metodológico final:*

El artefacto opera como una aplicación web **ASP.NET Core (.NET 10)** estructurada alrededor de la biblioteca modular `AsignacionPedidos` (módulos M1–M4 y motor de simulación) y los servicios web `ModuloConfiguracion` (M5) y `ModuloInterfaz` (M6). La interfaz se organiza en cuatro vistas diferenciadas por rol:

1. **Cliente (`/Index`):** selecciona un producto del catálogo disponible, visualiza los restaurantes elegibles ordenados por puntaje multiobjetivo con su tiempo estimado y nivel de carga (además de los locales no elegibles con su motivo), y confirma el pedido eligiendo un restaurante específico o delegando la selección óptima al método.
2. **Restaurante (`/Restaurante`):** cada cocina administra autónomamente sus propios datos declarados (disponibilidad abierto/cerrado, capacidad máxima, tiempos base de preparación por producto) y libera pedidos completados para habilitar nuevos cupos.
3. **Administración (`/Admin` — M5):** ajusta dinámicamente los pesos de la función multiobjetivo ($w_1$ tiempo / $w_2$ carga) mediante modos operativos predefinidos (*Normal 60/40*, *Hora Pico 20/80*, *Express 85/15*) o control deslizante fino sin recompilar ni reiniciar el sistema.
4. **Simulación y Evaluación (`/Simulacion` — Sprint 4):** ejecuta en vivo la experimentación controlada de los 5 escenarios reproducibles comparando la Heurística Multiobjetivo contra FCFS bajo la política activa del Módulo 5, despliega el reparto de carga por restaurante, ejecuta el análisis de sensibilidad de pesos y permite exportar los resultados en formato CSV.

Para la fase actual de prototipo y demostración empírica, los datos de restaurantes, catálogo y estados de pedidos se gestionan en memoria mediante estructuras desacopladas listas para sustituirse por persistencia en PostgreSQL y MongoDB en un despliegue productivo. La suite automatizada cuenta con **82 pruebas unitarias e integración en xUnit** (71 de núcleo M1–M4/FCFS y 11 de experimentación controlada Sprint 4) que verifican el cumplimiento de los requerimientos REQ-01 a REQ-07 y los criterios de calidad ISO/IEC 25010.
