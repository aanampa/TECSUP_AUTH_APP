# AuthProject

Proyecto de autenticación ASP.NET Core 8.0 con soporte para autenticación por email/password y autenticación de dos factores (2FA) usando Google Authenticator.

## Características

- ✅ Autenticación con email y contraseña
- ✅ Autenticación de dos factores (2FA) con Google Authenticator
- ✅ Gestión de sesiones con cookies
- ✅ Sistema de roles (Administrador, Gerente, Supervisor, Usuario)
- ✅ Logging con NLog
- ✅ Dockerizado con SQL Server

## Tecnologías

- **Framework**: ASP.NET Core 8.0 MVC
- **Base de datos**: SQL Server 2022
- **Autenticación**: Cookie Authentication, Google Authenticator (OTP)
- **Logging**: NLog
- **Contenedores**: Docker & Docker Compose

## Requisitos Previos

- Docker Desktop
- (Opcional) .NET 8.0 SDK para desarrollo local

## Inicio Rápido con Docker

### 1. Clonar o descargar el proyecto

```bash
cd AuthProject
```

### 2. Iniciar los contenedores

```bash
docker-compose up -d
```

Esto iniciará:
- **SQL Server** en el puerto `14330`
- **Aplicación web** en el puerto `5000`
- **Inicialización de BD** (se ejecuta una vez y crea la base de datos con datos iniciales)

### 3. Acceder a la aplicación

Abrir el navegador en: [http://localhost:5000](http://localhost:5000)

## Usuarios de Prueba

| Email | Password | Rol | MFA Habilitado |
|-------|----------|-----|----------------|
| admin@empresa.com | admin123 | Administrador | No |
| usuario1@empresa.com | user123 | Usuario | No |
| usuario2@empresa.com | user456 | Supervisor | Sí |
| gerente@empresa.com | gerente123 | Gerente | No |
| antonio.anampa@gmail.com | admin123 | Administrador | Sí |

## Estructura del Proyecto

```
AuthProject/
├── AuthProject/
│   ├── Controllers/         # Controladores MVC
│   ├── Models/             # Modelos y ViewModels
│   ├── Services/           # Servicios (Auth, Google Auth, Logging)
│   ├── Views/              # Vistas Razor
│   ├── Logs/               # Archivos de log (generados)
│   └── appsettings.json    # Configuración de la aplicación
├── db/
│   ├── init-db.sql         # Script de inicialización de BD
│   ├── 01_auth_db.sql      # Script original de tablas
│   └── 02_auth_datos.sql   # Script original de datos
├── Dockerfile              # Imagen Docker de la aplicación
├── docker-compose.yml      # Orquestación de contenedores
└── README.md              # Este archivo
```

## Comandos Docker Útiles

### Ver logs de los contenedores
```bash
# Ver todos los logs
docker-compose logs -f

# Ver logs de la aplicación web
docker-compose logs -f webapp

# Ver logs de SQL Server
docker-compose logs -f sqlserver
```

### Detener los contenedores
```bash
docker-compose down
```

### Detener y eliminar volúmenes (limpieza completa)
```bash
docker-compose down -v
```

### Reconstruir la aplicación
```bash
docker-compose up -d --build webapp
```

### Ver estado de los contenedores
```bash
docker-compose ps
```

## Conectarse a SQL Server

Puedes conectarte a SQL Server usando SQL Server Management Studio (SSMS) o Azure Data Studio:

- **Servidor**: `localhost,14330`
- **Usuario**: `sa`
- **Contraseña**: `YourStrong@Password123`
- **Base de datos**: `auth_db`

## Configuración de Google Authenticator

### Para habilitar 2FA en un usuario:

1. Iniciar sesión en la aplicación
2. Ir a la opción de configuración de Google Authenticator
3. Escanear el código QR con la app Google Authenticator en tu dispositivo móvil
4. Ingresar el código de verificación de 6 dígitos
5. El 2FA quedará habilitado para tu cuenta

### Apps compatibles:
- Google Authenticator (iOS/Android)
- Microsoft Authenticator
- Authy
- Cualquier app compatible con TOTP (Time-based One-Time Password)

## Desarrollo Local (sin Docker)

### 1. Configurar SQL Server local

Actualizar la cadena de conexión en `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=auth_db;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

### 2. Crear la base de datos

Ejecutar el script `db/init-db.sql` en SQL Server.

### 3. Ejecutar la aplicación

```bash
cd AuthProject
dotnet restore
dotnet run
```

La aplicación estará disponible en `https://localhost:5001` o `http://localhost:5000`.

## Configuración

### Variables de Entorno (Docker)

El archivo `docker-compose.yml` contiene las siguientes configuraciones:

- `ASPNETCORE_ENVIRONMENT`: Entorno de ejecución (Development/Production)
- `ConnectionStrings__DefaultConnection`: Cadena de conexión a SQL Server
- `Authentication__Google__ClientId`: Client ID de Google OAuth (para Google Authenticator)
- `Authentication__Google__ClientSecret`: Client Secret de Google OAuth

### Puertos

- **Aplicación Web**: `5000:8080`
- **SQL Server**: `14330:1433`

## Seguridad

⚠️ **IMPORTANTE**: Este proyecto incluye credenciales de ejemplo. Para producción:

1. Cambiar la contraseña de SQL Server (`SA_PASSWORD`)
2. Actualizar las credenciales de Google OAuth
3. Usar variables de entorno o Azure Key Vault para secretos
4. Habilitar HTTPS
5. Configurar Data Protection con un proveedor persistente

## Logging

Los logs se almacenan en:
- **Contenedor**: `/app/Logs`
- **Host**: `./AuthProject/Logs`

Los logs incluyen:
- Intentos de autenticación
- Errores de aplicación
- Configuración de MFA
- Operaciones de usuario

## Estructura de Base de Datos

### Tabla: Usuario
- Id (int, PK, Identity)
- Email (nvarchar(100))
- Password (nvarchar(100))
- Nombre (nvarchar(100))
- Rol (nvarchar(50))
- Departamento (nvarchar(100))
- GoogleAuthKey (nvarchar(100))
- IsGoogleAuthEnabled (bit)
- TwoFactorEnabled (bit)
- FechaCreacion (datetime)

### Tabla: Logs
- Id (int, PK, Identity)
- Fecha (datetime)
- Nivel (nvarchar(50))
- Mensaje (nvarchar(max))
- Usuario (nvarchar(100))
- Excepcion (nvarchar(max))

## Solución de Problemas

### El contenedor de SQL Server no inicia
```bash
# Verificar los logs
docker-compose logs sqlserver

# Limpiar volúmenes y reiniciar
docker-compose down -v
docker-compose up -d
```

### La aplicación no se conecta a la base de datos
```bash
# Verificar que SQL Server esté healthy
docker-compose ps

# Verificar que la base de datos se inicializó
docker-compose logs db-init
```

### Error "Database does not exist"
```bash
# Reiniciar el contenedor de inicialización
docker-compose down
docker-compose up -d
```

## Licencia

Este proyecto es de uso educativo.

## Autor

Desarrollado para el curso de Arquitectura - Módulo 4
