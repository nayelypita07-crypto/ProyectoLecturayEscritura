# FoodPoint

Plataforma web en **ASP.NET Core (Razor Pages)** con persistencia híbrida (**PostgreSQL + MongoDB**) para la gestión de pedidos de comida, estaciones de cocina en tiempo real, administración de catálogos e imágenes, y ajuste de políticas heurísticas de asignación.

---

## Arquitectura y Persistencia Híbrida

FoodPoint separa los datos según su naturaleza para mantener consistencia operativa y flexibilidad en el catálogo visual:

* **PostgreSQL (`Npgsql`)**: almacena datos transaccionales y de estado operativo:
  * Tabla `restaurantes`: `id`, `nombre`, `disponible`, `capacidad_maxima`, `pedidos_activos`.
  * Tabla `pedidos`: `id`, `producto`, `restaurante_elegido_id`, `restaurante_asignado_id`, `estado`, `tiempo_estimado`, `motivo`.
* **MongoDB (`MongoDB.Driver`)**: almacena catálogos dinámicos y recursos multimedia:
  * Base de datos / colección `catalogos_restaurantes`: documentos por `restauranteId` con `imagenLogoBase64` y el arreglo `productos` (`nombre`, `tiempoPreparacionMin`, `precio`, `imagenBase64`).
* **Lógica de asignación (`AsignadorHeuristico` / `ModuloInterfaz`)**: evalúa disponibilidad, capacidad y tiempos de preparación ponderados con la política configurada por administración.

---

## Roles y Flujos de Trabajo

La aplicación organiza sus vistas por rol bajo `src/AsignacionPedidos/AsignacionPedidos.Web/Pages/`:

* **Login (`/Login`)**: inicio de sesión con correo y contraseña y accesos rápidos de prueba por perfil:
  * Cliente (`cliente@demo.com` / `Cliente123*`)
  * Restaurante (`parrilla@demo.com`, `burger@demo.com` / `Cocina123*`)
  * Administrador (`admin@demo.com` / `Admin123*`)
* **Cliente (`/Cliente/Index`)**: consulta de platos, tiempos estimados, precios, ocupación de cocina, recomendación automática o elección manual y confirmación de pedidos.
* **Restaurante**:
  * **Cocina en Vivo (`/Restaurante/Index`)**: estación de comandas activas por ticket, foto del plato, tiempo estimado y despacho pedido por pedido (con aislamiento por `RestauranteIdActivo` en sesión para cuentas de restaurante).
  * **Menú e Imágenes (`/Restaurante/Menu`)**: actualización de disponibilidad, capacidad máxima, tiempos de preparación, precios y subida de imágenes (logo del local y fotos de platos en formato `PNG`, `JPG` o `WEBP`, hasta `2.5 MB`) persistidas en MongoDB.
* **Administrador (`/Admin/Index`)**: configuración global de la política de asignación (modos rápidos y ajuste porcentual entre rapidez de entrega y cuidado de cocina) y vista general del estado de los locales.

---

## Guía para Replicar el Entorno en Otro Equipo

### 1. Requisitos previos
* **.NET SDK** instalado (compatible con `src/AsignacionPedidos/AsignacionPedidos.slnx`).
* **PostgreSQL** en ejecución.
* **MongoDB** en ejecución (y opcionalmente **MongoDB Compass** para inspeccionar documentos y cadenas Base64).
* **Git** configurado.

### 2. Clonar y compilar el proyecto
```bash
git clone <URL_DEL_REPOSITORIO>
cd <CARPETA_DEL_PROYECTO>
dotnet restore src\AsignacionPedidos\AsignacionPedidos.slnx
dotnet build src\AsignacionPedidos\AsignacionPedidos.slnx
```

### 3. Configurar cadenas de conexión (PostgreSQL y MongoDB)
Revisa el archivo de configuración de la aplicación web (`appsettings.json` o `appsettings.Development.json` dentro de `src/AsignacionPedidos/AsignacionPedidos.Web/`) y asegúrate de que existan las claves `ConnectionStrings:Postgres` y la configuración de MongoDB apuntando a las instancias locales de cada compañero (usa `appsettings.Development.json` o variables de entorno para no exponer credenciales locales).

### 4. Preparar las bases de datos
1. **PostgreSQL**: crea la base de datos configurada en `Postgres` y asegúrate de que existan las tablas `restaurantes` y `pedidos` con los datos iniciales de restaurantes.
2. **MongoDB**: al iniciar la aplicación y guardar cambios desde **Menú e Imágenes**, se crean/actualizan los documentos en la colección `catalogos_restaurantes` (`imagenLogoBase64` y `productos[].imagenBase64`). Puedes verificarlo en MongoDB Compass.

### 5. Ejecutar la aplicación
```bash
dotnet run --project src\AsignacionPedidos\AsignacionPedidos.Web\AsignacionPedidos.Web.csproj
```

---

## Flujo Recomendado en Git (Rama primero, luego `develop`)

Para no perder avances ni mezclar cambios sin revisar en `develop`:

1. **Crear y cambiar a una rama de trabajo** desde tu rama actual:
   ```bash
   git status
   git checkout -b feat/foodpoint-roles-multimedia-cocina
   ```
2. **Revisar archivos modificados/nuevos** (asegúrate de no subir archivos temporales o secretos locales):
   ```bash
   git status
   ```
3. **Hacer commit y subir la rama al remoto**:
   ```bash
   git add .
   git commit -m "feat(foodpoint): roles, login, subida de imagenes a MongoDB y estacion de cocina"
   git push -u origin feat/foodpoint-roles-multimedia-cocina
   ```
4. **Integrar a `develop` tras validar en equipo** (mediante Pull Request o merge local revisado):
   ```bash
   git checkout develop
   git pull origin develop
   git merge feat/foodpoint-roles-multimedia-cocina
   git push origin develop
   ```