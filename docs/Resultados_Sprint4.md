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
- El protocolo ejecuta dos niveles de evaluación:
  1. **Corrida determinista de referencia (1 semilla fija, 0 % de variación):** reproduce exactamente el modelo base de comparación (exportada en [resultados_sprint4.csv](resultados_sprint4.csv)).
  2. **Evaluación robusta multi-semilla (30 semillas independientes por escenario, ±20 % de variación en el tiempo real de preparación):** introduce incertidumbre uniforme en $[0{,}80;\, 1{,}20]$ sobre el tiempo real que tarda la cocina (reflejando CR-3), aplicando el mismo factor determinista por `Pedido.Id` a ambos métodos para preservar la equidad experimental, y reporta **promedio y rango [mín–máx]** (exportada en [resultados_sprint4_30semillas.csv](resultados_sprint4_30semillas.csv)).
- Al asignarse un pedido en el minuto $t$, el simulador programa la liberación de cocina en $t + t_{\text{real}}$, invocando `LiberarYReasignar` para procesar la cola FIFO y registrar esperas reales en cola (`TiempoEsperaEnColaMin`).
- Ambos motores respetan la elección explícita del cliente (`RestauranteElegidoId`) y la restricción fija de capacidad (`CapacidadMaxima`, REQ-03).

### Catálogo de escenarios simulados

| Código | Escenario | Restaurantes | Pedidos | Semilla base | Propósito experimental |
| :--- | :--- | :---: | :---: | :---: | :--- |
| **E1** | Demanda Baja / Normal | 4 (cap. 4–5) | 30 | 101 | Operación diaria sin saturación; valida tiempos y reparto base. |
| **E2** | Hora Pico / Alta Demanda | 5 (cap. 3–5) | 120 | 202 | Alta tasa de llegadas (~1,2 ped/min); evalúa congestión, colas y SLA. |
| **E3** | Capacidades Asimétricas (Cuello de Botella) | 4 (cap. 2, 2, 6, 6) | 80 | 303 | Locales pequeños en los `Id` más bajos, diseñado intencionalmente para exponer a FCFS. |
| **E4** | Preferencia Mixta y Combos | 5 (cap. 3–5) | 100 | 404 | 35 % con restaurante elegido por el cliente y 30 % combos multiproducto. |
| **E5** | Estrés y Escalabilidad (ISO/IEC 25010) | 10 (cap. 3–7) | 500 | 505 | Carga intensiva (~4,5 ped/min); evalúa desempeño computacional y estabilidad. |

### Métricas evaluadas (§4.1)
1. **Tiempo promedio de espera en cola** (`min`) y **tiempo total promedio** (`espera + preparación real`, `min`).
2. **Porcentaje de pedidos atendidos dentro del tiempo comprometido (SLA)** (`DentroDelSLA`).
3. **Reparto de la carga entre restaurantes:** desviación estándar de la ocupación promedio temporal (`Desv. Carga %`, menor = más equilibrado) y brecha entre el restaurante más y menos cargado (`Brecha Máx–Mín %`).
4. **Tiempo de ejecución del motor:** promedio por decisión (`µs`) y tiempo total acumulado (`ms`), medido con `Stopwatch` (eficiencia de desempeño ISO/IEC 25010).
5. **Invariante de capacidad (REQ-03):** conteo de violaciones de `CapacidadMaxima` en cada instante (objetivo estricto: `0`).

---

## 2. Resultados Comparativos: Evaluación Robusta (30 Semillas, ±20 % Variación CR-3)

Datos generados con `dotnet run --project src/AsignacionPedidos/AsignacionPedidos.Demo -- --sprint4 --csv docs/resultados_sprint4.csv --csv-multi docs/resultados_sprint4_30semillas.csv` (archivo [resultados_sprint4_30semillas.csv](resultados_sprint4_30semillas.csv)). Se reporta **promedio [mín–máx]** sobre 30 semillas independientes con política **60/40** frente a **FCFS** (0 violaciones de capacidad en las 300 corridas).

| Esc. | Método | Espera Cola (min) prom [rango] | Tiempo Total (min) prom [rango] | Cumpl. SLA (%) prom [rango] | Desv. Carga (%) prom [rango] | Gana SLA / Carga (de 30) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| **E1** | FCFS | 0,00 [0,00–0,00] | 14,68 [12,42–16,70] | 92,6% [80,0–100,0] | 27,6% [22,5–31,6] | — |
| **E1** | **Heurística (60/40)** | 0,00 [0,00–0,00] | **11,73** [9,38–14,23] | **100,0%** [100,0–100,0] | **7,3%** [3,7–11,8] | 25 gana (5 emp.) / 30 |
| **E2** | FCFS | 1,18 [0,08–2,86] | 14,57 [12,70–16,96] | 75,9% [55,8–90,0] | 6,9% [2,4–10,9] | — |
| **E2** | **Heurística (60/40)** | **0,92** [0,01–2,32] | **13,92** [11,63–16,02] | **80,2%** [60,8–95,0] | **2,9%** [0,9–5,9] | 27 gana (1 emp.) / 29 |
| **E3** | FCFS | 0,01 [0,00–0,07] | 13,67 [12,40–14,46] | 83,5% [71,2–93,8] | 15,7% [10,0–23,3] | — |
| **E3** | **Heurística (60/40)** | 0,01 [0,00–0,12] | **13,23** [11,59–14,26] | **88,1%** [80,0–97,5] | **9,3%** [5,1–14,5] | 26 gana (1 emp.) / 30 |
| **E4** | FCFS | 2,02 [0,94–4,38] | 19,91 [17,63–23,08] | 65,4% [44,0–84,0] | 9,5% [4,8–14,4] | — |
| **E4** | **Heurística (60/40)** | **1,44** [0,59–3,03] | **18,93** [16,52–21,24] | **73,3%** [53,0–91,0] | **4,4%** [1,8–9,1] | 28 gana (1 emp.) / 30 |
| **E5** | FCFS | 12,68 [9,51–16,28] | 30,24 [26,96–34,51] | 29,3% [21,2–35,4] | 3,2% [2,1–4,4] | — |
| **E5** | **Heurística (60/40)** | **11,14** [8,23–14,46] | **28,37** [25,01–32,41] | **34,9%** [26,8–42,2] | **2,2%** [1,4–3,2] | 30 gana (0 emp.) / 29 |

### Resumen de mejoras promedio (30 semillas, ±20 %)

| Escenario | Δ Espera en Cola | Δ Tiempo Total | Δ Cumplimiento SLA | Reducción Desv. Carga |
| :--- | :---: | :---: | :---: | :---: |
| **E1 — Demanda Baja** | 0,00 min | **−2,95 min** | **+7,4 pp** | **−73,6%** |
| **E2 — Hora Pico** | **−0,26 min** | **−0,65 min** | **+4,3 pp** | **−57,7%** |
| **E3 — Capacidades Asimétricas** | 0,00 min | **−0,43 min** | **+4,6 pp** | **−40,5%** |
| **E4 — Preferencia Mixta y Combos** | **−0,59 min** | **−0,97 min** | **+7,8 pp** | **−53,5%** |
| **E5 — Estrés (500 pedidos)** | **−1,54 min** | **−1,87 min** | **+5,6 pp** | **−31,2%** |

---

## 3. Corrida Determinista Base (1 Semilla, 0 % Variación)

Para trazabilidad directa con la corrida inicial determinista ([resultados_sprint4.csv](resultados_sprint4.csv)):

| Esc. | Método | Asig. | Encolados | Espera Prom. (min) | Prep. Prom. (min) | Total Prom. (min) | Cumpl. SLA (%) | Desv. Carga (%) | Brecha Máx–Mín (%) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **E1** | FCFS | 30 | 0 | 0,00 | 12,74 | 12,74 | 100,0% | 27,0% | 71,4% |
| **E1** | **Heurística (60/40)** | 30 | 0 | 0,00 | 10,32 | 10,32 | 100,0% | 5,8% | 14,7% |
| **E2** | FCFS | 120 | 66 | 1,47 | 13,15 | 14,62 | 74,2% | 7,2% | 22,3% |
| **E2** | **Heurística (60/40)** | 120 | 59 | 1,02 | 12,70 | 13,71 | 81,7% | 3,7% | 9,9% |
| **E3** | FCFS | 80 | 0 | 0,00 | 14,10 | 14,10 | 72,5% | 15,3% | 38,2% |
| **E3** | **Heurística (60/40)** | 80 | 0 | 0,00 | 13,48 | 13,48 | 90,0% | 11,6% | 30,1% |
| **E4** | FCFS | 100 | 37 | 0,96 | 18,00 | 18,96 | 74,0% | 8,5% | 24,6% |
| **E4** | **Heurística (60/40)** | 100 | 36 | 0,85 | 18,02 | 18,87 | 72,0% | 3,3% | 9,7% |
| **E5** | FCFS | 500 | 424 | 14,67 | 17,95 | 32,62 | 25,2% | 3,2% | 10,3% |
| **E5** | **Heurística (60/40)** | 500 | 400 | 13,01 | 17,65 | 30,66 | 32,6% | 1,7% | 5,9% |

---

## 4. Análisis de Sensibilidad de Pesos (Módulo 5 / REQ-06)

Sobre el escenario **E2 (Hora Pico, 120 pedidos)** se evaluaron los tres perfiles operativos configurables del Módulo 5 promediados sobre **30 semillas independientes con ±20 % de variación**:

| Perfil Operativo | Pesos ($w_1 / w_2$) | Espera Prom. [rango] (min) | Total Prom. [rango] (min) | Cumpl. SLA [rango] (%) | Desv. Carga [rango] (%) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Modo Normal** | 0,60 / 0,40 | 0,92 [0,01–2,32] | 13,92 [11,63–16,02] | 80,2% [60,8–95,0] | 2,9% [0,9–5,9] |
| **Modo Hora Pico** | 0,20 / 0,80 | 1,04 [0,01–2,58] | 14,16 [11,88–16,27] | 77,9% [55,0–93,3] | 2,2% [0,8–4,4] |
| **Modo Express** | 0,85 / 0,15 | 0,92 [0,00–2,34] | 13,87 [11,47–16,06] | 80,0% [55,0–95,8] | 3,3% [1,5–7,0] |

**Interpretación prudente:** Las diferencias en cumplimiento de SLA (entre 77,9 % y 80,2 %) y tiempo total promedio (13,87 a 14,16 min) son **pequeñas y presentan rangos ampliamente solapados**, por lo que **no resultan concluyentes** para declarar un único perfil como estrictamente superior en tiempo o SLA. El efecto más consistente se observa en el balanceo de carga: priorizar $w_2 = 0{,}80$ (Modo Hora Pico) reduce la desviación estándar promedio de ocupación a `2,2%` frente a `3,3%` en Modo Express.

---

## 5. Hallazgos Principales y Tiempos de Ejecución

1. **Equilibrio de carga consistente:** En las 30 semillas con ±20 % de variación, la heurística redujo la desviación estándar promedio de ocupación entre **−31,2 % y −73,6 %** frente a FCFS, logrando menor dispersión de carga en 29 o 30 de las 30 semillas de cada escenario.
2. **Mejoras en SLA y tiempo total bajo incertidumbre:** En E1, E2, E3 y E5 la heurística superó consistentemente a FCFS en promedio (+4,3 a +7,8 pp en SLA). En **E1 y E3 la espera en cola es prácticamente nula (0,00–0,01 min)**, por lo que la mejora proviene de asignar restaurantes con menor tiempo de preparación y carga, no de reducir filas.
3. **Comportamiento en E4 (Preferencia Mixta y Combos):** En la corrida determinista inicial de 1 semilla, la heurística no mejoró el SLA (−2,0 pp; 2 pedidos de 100); dicha diferencia fue pequeña y **no se puede atribuir a la preferencia del cliente**, dado que FCFS también la respeta. Al ampliar el análisis a 30 semillas con ±20 % de variación, la heurística promedió **+7,8 pp en SLA** (ganando en 28/30 semillas) y **−53,5 %** en desviación de carga.
4. **Eficiencia de desempeño (ISO/IEC 25010):** En E5 (500 pedidos), la heurística completó todas las decisiones en **alrededor de 5–12 ms acumulados (alrededor de 10 ms en la corrida de referencia, valor que depende del equipo)**. En E1 el promedio por decisión en la primera corrida aparece más alto (~21 µs) debido al **arranque del compilador JIT** de .NET, estabilizándose en valores menores conforme avanza la ejecución.
5. **Cumplimiento estricto de capacidad (REQ-03):** Se registraron **0 violaciones de `CapacidadMaxima`** en todas las corridas y perfiles.

---

## 6. Limitaciones del Estudio Experimental

Para interpretar con rigor científico los resultados del Sprint 4, se documentan las siguientes limitaciones:

1. **Dependencia de semilla en corridas únicas (mitigada):** La corrida base de referencia utiliza una sola semilla sin repeticiones, donde fluctuaciones pequeñas (como −2,0 pp en E4) no permiten sacar conclusiones definitivas. Esta limitación se mitigó incorporando la evaluación con **30 semillas independientes** (reportando promedio y rango), aunque los escenarios siguen siendo sintéticos.
2. **Modelo sintético del tiempo real de preparación (CR-3):** En la corrida base el simulador emplea la misma fórmula del Módulo 2 tanto para estimar como para realizar el tiempo de preparación, mientras que el Taller 1 establece que dicho tiempo es variable e incierto (CR-3). En la evaluación multi-semilla se incorporó una variación aleatoria uniforme de **±20 %** sobre el tiempo real para mitigar esta limitación; no obstante, no se dispone aún de registros reales de cocinas independientes.
3. **Diseño dirigido del Escenario E3:** E3 se construyó deliberadamente colocando los locales de menor capacidad (cap. 2) en los `Id` más bajos (1 y 2) para exponer el sesgo estructural de FCFS por orden de identificador; en redes donde los locales más grandes coincidan con los `Id` iniciales, la brecha frente a FCFS sería menor.
4. **Origen de la mejora en escenarios sin cola (E1 y E3):** En E1 y E3 la espera en cola es cero (o prácticamente nula), por lo que las ganancias observadas responden a un menor tiempo de preparación por menor carga inicial, no a una reducción de colas de espera.
5. **Alcance de la cobertura automática de pruebas:** Las **87 pruebas automáticas en xUnit** (71 del núcleo M1–M4/FCFS y 16 del simulador Sprint 4) verifican la lógica algorítmica y el motor experimental; la capa web y de persistencia (M5 y M6 en `AsignacionPedidos.Web`) aún no cuenta con pruebas automáticas de integración end-to-end.

---

## 7. Verificación de Requerimientos y Calidad (ISO/IEC 25010)

| Código | Descripción | Módulo(s) | Evidencia de Verificación | Estado |
| :--- | :--- | :---: | :--- | :---: |
| **REQ-01** | Filtrar restaurantes elegibles (disponibles y con todos los productos). | M1 | `ModuloElegibilidad` + pruebas automáticas `M1_*` en `PruebasMetodo.cs`. | Verificado (xUnit) |
| **REQ-02** | Puntaje multiobjetivo y recomendación ordenada respetando elección del cliente. | M2, M3, M4 | `ModuloEvaluador`, `AsignadorHeuristico.Recomendar` + pruebas `M3_*`, `M4_Respeta*` y E4. | Verificado (xUnit) |
| **REQ-03** | No superar la capacidad máxima y gestionar cola de espera FIFO con reasignación. | M4 | `ModuloCapacidad`, `LiberarYReasignar` + 0 violaciones en 300 corridas. *(Pendiente sincronizar cola persistida en web al integrar Sprint 3 y 4).* | Verificado en núcleo |
| **REQ-04** | Estimar el tiempo de preparación según productos y carga vigente. | M2 | `ModuloEstimador.EstimarTiempo` + pruebas automáticas `M2_*`. | Verificado (xUnit) |
| **REQ-05** | Decisión incremental heurística (sin programación entera). | M3 | Evaluación $O(R)$ por pedido (~5–12 ms en 500 pedidos, según equipo). | Verificado (xUnit) |
| **REQ-06** | Parámetros y pesos configurables sin tocar el código. | M5 | `ConfiguracionHeuristica`, `ModuloConfiguracion`, MongoDB (`configuracion_metodo`), vista `/Admin` y sensibilidad en E2. *(Verificación manual en web).* | Implementado |
| **REQ-07** | Usar solo datos declarados por cada restaurante y entregar asignación + tiempo estimado. | M1, M2, M6 | `ModuloInterfaz`, vistas por rol y `Resultado`. *(Verificación manual en web).* | Implementado |
| **ISO 25010** | Eficiencia de desempeño, mantenibilidad y adecuación funcional. | M1–M6 + Sim. | Arquitectura modular, alrededor de 10 ms en E5 (según equipo), 87/87 pruebas xUnit en núcleo y simulador. | Verificado |

---

## 8. Operación del Artefacto en su Entorno de Práctica (Resumen de Integración)

El artefacto opera como una aplicación web **ASP.NET Core (.NET 10)** estructurada alrededor de la biblioteca `AsignacionPedidos` (módulos M1–M4 y motor de simulación) y la capa web del Sprint 3 con persistencia híbrida en **PostgreSQL** (`Npgsql`, tablas `restaurantes` y `pedidos`) y **MongoDB** (`MongoDB.Driver`, colecciones `catalogos_restaurantes` y `configuracion_metodo`). La vista `/Simulacion` y la consola `AsignacionPedidos.Demo` permiten ejecutar tanto la corrida determinista de referencia como la evaluación robusta de 30 semillas (±20 % CR-3) con exportación directa a CSV. La integración final de `Simulacion.cs`, `EscenariosSimulacion.cs`, `PruebasSimulacion.cs` y `/Simulacion` sobre la versión definitiva del Sprint 3 (una vez aplicadas las correcciones del PR #5, incluida la cola persistida en la web) dejará el sistema unificado para la fase de demostración y evaluación empírica.
