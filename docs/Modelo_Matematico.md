# Modelo Matemático de la Heurística de Asignación Dinámica

Este documento formaliza el modelo matemático implementado en la biblioteca `AsignacionPedidos` (módulos `ModuloElegibilidad`, `ModuloEstimador`, `ModuloEvaluador` y `ModuloCapacidad`) para asignar pedidos a restaurantes independientes considerando disponibilidad, carga operativa, capacidad máxima y tiempo estimado de preparación.

---

## 1. Conjuntos y Variables

Sea $P$ un pedido entrante (compuesto por uno o varios productos) y sea $R$ el conjunto de restaurantes registrados.

### Elegibilidad (`ModuloElegibilidad`)
El subconjunto $E \subseteq R$ de restaurantes elegibles para el pedido $P$ está formado por los locales que se encuentran disponibles (`Disponible = true`) y que ofrecen todos los productos solicitados en $P$:

$$E = \{\, r \in R \mid r \text{ está abierto y ofrece todos los productos de } P \,\}$$

Si $E = \emptyset$, el pedido no puede ser atendido y finaliza en estado `SinOpciones`.

### Carga operativa (`Restaurante.Carga`)
Para cada restaurante $r \in E$, con $a(r)$ pedidos activos en preparación y capacidad máxima $K(r) \ge 0$, su carga operativa normalizada $c(r) \in [0, 1]$ se define como:

$$c(r) = \begin{cases} \dfrac{a(r)}{K(r)}, & \text{si } K(r) > 0 \\[6pt] 1, & \text{si } K(r) = 0 \end{cases}$$

### Tiempo estimado de preparación (`ModuloEstimador`)
El tiempo estimado $T(r, P)$ combina la suma de los tiempos base declarados por el restaurante $r$ para cada producto $p \in P$, escalada por su carga operativa vigente:

$$T(r, P) = \left( \sum_{p \in P} t_{\text{base}}(r, p) \right) \times \bigl(1 + c(r)\bigr)$$

### Tiempo normalizado (`ModuloEvaluador`)
Para expresar tiempo y carga en la misma escala adimensional $[0, 1]$, el tiempo estimado de cada restaurante elegible se normaliza respecto al máximo del conjunto $E$:

$$T_n(r) = \frac{T(r, P)}{\max\{\, T(k, P) : k \in E \,\}}$$

*(Si el máximo fuese cero, se adopta $T_n(r) = 0$.)*

---

## 2. Función de Puntaje Multiobjetivo (`ModuloEvaluador`)

El evaluador asigna a cada restaurante $r \in E$ un puntaje escalarizado $S(r)$ a **minimizar**, definido como una combinación convexa del tiempo normalizado y la carga operativa:

$$S(r) = w_1 \cdot T_n(r) + w_2 \cdot c(r)$$

sujeta a las restricciones de configuración (`ConfiguracionHeuristica` y `ModuloEvaluador.ValidarPesos`):

$$w_1 \ge 0, \qquad w_2 \ge 0, \qquad w_1 + w_2 = 1$$

Los restaurantes elegibles se ordenan de menor a mayor puntaje $S(r)$. En caso de empate exacto, se aplica un desempate determinista por menor identificador (`Restaurante.Id`).

---

## 3. Regla de Decisión y Control de Capacidad (`ModuloCapacidad`)

La capacidad máxima $K(r)$ es un **límite duro**: en ningún instante puede asignarse un pedido si $a(r) \ge K(r)$.

1. **Cliente con preferencia explícita (`RestauranteElegidoId`):**
   - Si el restaurante elegido pertenece a $E$ y tiene cupo libre ($a(r) < K(r)$), el pedido se le asigna directamente e incrementa $a(r)$ en 1.
   - Si el restaurante elegido pertenece a $E$ pero alcanzó su capacidad ($a(r) = K(r)$), el pedido no se desvía a otro local: ingresa en estado `EnEspera` a la cola FIFO informando su tiempo estimado.
   - Si el restaurante elegido no pertenece a $E$ (no existe, está cerrado o no ofrece el producto), se devuelve `SinOpciones`.
2. **Cliente sin preferencia explícita:**
   - Se selecciona el restaurante $r \in E$ con **menor puntaje $S(r)$** que disponga de cupo libre ($a(r) < K(r)$) y se incrementa $a(r)$ en 1.
   - Si ningún restaurante elegible tiene cupo libre, el pedido ingresa en estado `EnEspera` a la cola FIFO informando el tiempo estimado de la mejor opción ordenada.
3. **Liberación y reasignación (`LiberarYReasignar`):**
   - Cuando un restaurante termina un pedido y libera un cupo, la cola FIFO se recorre en orden de llegada y se promueven los pedidos que puedan asignarse ahora, respetando la preferencia del cliente si existe y evitando que un pedido bloqueado por un restaurante lleno impida asignar a pedidos posteriores que sí tienen cupo en otro local.

---

## 4. Estrategias Operativas Configurables (Módulo 5)

Sin modificar el código del motor, los pesos $(w_1, w_2)$ se ajustan en tres modos predefinidos:

| Modo | Peso tiempo ($w_1$) | Peso carga ($w_2$) | Ecuación de puntaje | Prioridad operativa |
| :--- | :---: | :---: | :--- | :--- |
| **Equilibrado** | 0,60 | 0,40 | $S(r) = 0{,}60\,T_n(r) + 0{,}40\,c(r)$ | Balance general entre rapidez de entrega y ocupación de cocinas. |
| **Hora Pico** | 0,20 | 0,80 | $S(r) = 0{,}20\,T_n(r) + 0{,}80\,c(r)$ | Prioriza repartir la carga y proteger cocinas con mayor ocupación. |
| **Entrega Rápida** | 0,85 | 0,15 | $S(r) = 0{,}85\,T_n(r) + 0{,}15\,c(r)$ | Prioriza asignar el restaurante con menor tiempo estimado de preparación. |

---

## 5. Métricas de Evaluación

El desempeño del método se mide mediante cinco indicadores definidos sobre los pedidos asignados y el estado de las cocinas:

- **Espera en cola:** $\text{espera} = t_{\text{asignación}} - t_{\text{llegada}}$ (en minutos; 0 si el pedido se asigna sin pasar por la cola FIFO).
- **Tiempo total:** $\text{tiempo total} = \text{espera en cola} + \text{tiempo de preparación}$ (en minutos).
- **Cumplimiento del tiempo comprometido (SLA):** porcentaje de pedidos asignados con tiempo comprometido definido que cumplen $\text{tiempo total} \le \text{tiempo comprometido}$.
- **Desbalance de carga:** desviación estándar de la ocupación entre los restaurantes disponibles (un valor menor indica un reparto más equilibrado).
- **Tiempo de decisión por pedido:** duración de cómputo del motor de asignación por cada decisión tomada, expresada en **microsegundos ($\mu\text{s}$)**.

---

## 6. Limitaciones del Modelo y de la Implementación Actual

- **Escenarios sintéticos:** las simulaciones se construyen con llegadas y tiempos generados sintéticamente (con incertidumbre controlada), al no disponer de un historial real de pedidos y cocinas independientes.
- **Un producto por pedido en la aplicación web:** aunque el núcleo (`Pedido.Productos` y `ModuloElegibilidad`/`ModuloEstimador`) soporta pedidos multiproducto, la interfaz web y el esquema relacional actual procesan un solo producto por pedido.
- **Datos de prueba:** los restaurantes, catálogos, tiempos base, cuentas de usuario y volúmenes utilizados en el entorno web y en las simulaciones corresponden a datos de prueba y demostración, no a establecimientos en operación real.
