# Atlantic City Challenge - Sistema de Cargas Masivas

Este proyecto es una plataforma de arquitectura de microservicios diseñada para procesar cargas masivas de archivos Excel de forma asíncrona, robusta y escalable.

## 🚀 Resumen de la Aplicación

La aplicación permite a los usuarios subir archivos `.xlsx` masivos (probados con millones de registros y hasta de 9GB) sin bloquear la interfaz. El sistema enruta el archivo a través de un Gateway seguro, lo valida estrictamente y luego lo encola para procesamiento en segundo plano usando RabbitMQ. 

Una vez procesado (cargado en SQL Server mediante `SqlBulkCopy` para un rendimiento extremo de milisegundos), el sistema envía automáticamente una notificación por correo electrónico al usuario indicando el éxito o el motivo exacto del rechazo.

### 🏗️ Arquitectura y Tecnologías
- **Frontend**: React, TypeScript, Vite, Axios.
- **API Gateway**: YARP (Yarp.ReverseProxy) en .NET 8, manejo de CORS y límites de tamaño dinámicos.
- **Microservicios (Backend)**: .NET 8 (AuthService, ControlService, ProcessingService, NotificationService).
- **Base de Datos**: SQL Server 2022 (con scripts de inicialización automática y persistencia de volúmenes).
- **Almacenamiento de Archivos**: SeaweedFS (Almacenamiento distribuido, alta escalabilidad).
- **Mensajería Asíncrona**: RabbitMQ.
- **Contenedorización**: Docker & Docker Compose.

---

## 🛠️ Pasos para levantar el proyecto completo

Asegúrate de tener instalado **Docker** y **Docker Compose** en tu sistema antes de comenzar.

### 1. Configurar credenciales (Opcional pero recomendado)
Si deseas que el servicio de notificaciones envíe correos electrónicos reales, debes configurar tus credenciales SMTP genéricas o de prueba.
Abre el archivo `docker-compose.yml` en la carpeta `docker/` y busca el servicio `notification-service`:

```yaml
  notification-service:
    environment:
      - SmtpSettings__SenderEmail=tu-correo@gmail.com
      - SmtpSettings__Username=tu-correo@gmail.com
      - SmtpSettings__Password=tu-contrasena-de-aplicacion
```
*Si usas Gmail, recuerda generar una "Contraseña de Aplicación" en lugar de usar tu contraseña habitual.*

### 2. Levantar los Microservicios (Backend)
Abre un terminal, navega a la carpeta `docker/` y ejecuta el comando de construcción y levantamiento:

```bash
cd docker
docker-compose up --build -d
```
Este comando descargará las imágenes base, construirá todos los microservicios en C#, levantará SeaweedFS, RabbitMQ y SQL Server.
> **Nota:** La base de datos y la estructura de tablas (`database.sql`) se crearán e inicializarán de forma 100% automática a través del contenedor `ac-db-setup`.

### 3. Levantar el Frontend (React)
Abre un **nuevo terminal** paralelo, navega a la carpeta del frontend y ejecuta el servidor de desarrollo:

```bash
cd src/Web
npm install
npm run dev
```

### 4. Ingresar a la Aplicación
1. Abre tu navegador web y entra a `http://localhost:5173` (o el puerto que indique Vite en el terminal).
2. Para ingresar, utiliza las credenciales genéricas por defecto:
   - **Correo**: `admin@example.com`
   - **Contraseña**: `admin123`

### 📥 5. Probar el flujo
1. Selecciona un archivo Excel (.xlsx) válido que contenga columnas: `Periodo, CodigoProducto, NombreProducto, Precio, Stock`.
2. Haz clic en "Procesar".
3. Mira cómo el archivo pasa a estado "En proceso" (RabbitMQ) y luego a "Finalizado" (o "Rechazado" si tiene errores).
4. Revisa tu bandeja de entrada; ¡deberías recibir un reporte por correo!
