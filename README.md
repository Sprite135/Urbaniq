# Urbaniq

Mi proyecto de portafolio es una tienda virtual de componentes de computadora. Puedes explorar el catálogo, elegir una variante, agregarla al carrito y hacer un pedido. El panel de administración permite gestionar productos, inventario y pedidos.

**Sebastian Cumpa** · [Perfil de GitHub](https://github.com/Sprite135)

![Catálogo de Urbaniq](docs/screenshots/urbaniq-catalogo.jpg)

## Cómo se guarda una compra

Cuando el cliente confirma el pedido, el backend valida el stock y calcula el total. El pedido, sus líneas y la actualización de inventario se guardan dentro de una transacción en SQL Server.

- `Orders` guarda la cabecera del pedido.
- `OrderItems` guarda cada producto comprado con su cantidad y su precio unitario. La clave foránea `OrderId` conecta las líneas con el pedido.
- Cada línea conserva el precio de la compra, así que el historial se puede consultar aunque cambie el precio del catálogo.

El frontend usa **React y TypeScript**. El backend usa **C#, ASP.NET Core y .NET 8**, con **Entity Framework Core y SQL Server**.

Los pagos y comprobantes del proyecto son de demostración.

> **Empresa ficticia:** Urbaniq Tecnología Académica S.A.C. — RUC 20000000000 (no válido) — Av. de la Innovación 123, Lima (dirección ficticia) — soporte@urbaniq.example.

![.NET](https://img.shields.io/badge/.NET-8.0-purple)
![React](https://img.shields.io/badge/React-18+-blue)
![TypeScript](https://img.shields.io/badge/TypeScript-5.0-blue)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-red)
![Docker](https://img.shields.io/badge/Docker-Ready-blue)
![CI/CD](https://img.shields.io/badge/CI%2FCD-GitHub%20Actions-green)

## 📋 Índice

- [Descripción del Proyecto](#descripción-del-proyecto)
- [Características](#características)
- [Stack Tecnológico](#stack-tecnológico)
- [Arquitectura](#arquitectura)
- [Requisitos Previos](#requisitos-previos)
- [Instalación](#instalación)
- [Configuración](#configuración)
- [Ejecución del Proyecto](#ejecución-del-proyecto)
- [Testing](#testing)
- [CI/CD Pipeline](#cicd-pipeline)
- [Estructura del Proyecto](#estructura-del-proyecto)
- [Despliegue](#despliegue)
- [Contribución](#contribución)
- [Licencia](#licencia)

---

## 🎯 Descripción del Proyecto

Urbaniq es una plataforma de e-commerce completa con:
- **Backend:** API RESTful con .NET 8 siguiendo Clean Architecture
- **Frontend:** SPA moderna con React 19 + TypeScript + Vite 8
- **Base de Datos:** SQL Server con Entity Framework Core
- **Caching:** Redis con fallback a DistributedMemoryCache
- **Pagos:** Stripe, Mercado Pago y Yape sandbox automático; Yape/Plin manual para comprobantes de demostración
- **Admin Panel:** Panel de administración completo


---

## ✨ Características

### 🛍️ Funcionalidades de E-commerce
- ✅ Catálogo de productos con filtros y búsqueda
- ✅ Carrito de compras completo
- ✅ Checkout multi-paso
- ✅ Múltiples métodos de pago (Stripe, Mercado Pago, Yape sandbox, Yape/Plin manual y Contra Entrega)
- ✅ Sistema de cupones avanzado
- ✅ Reviews y calificaciones
- ✅ Wishlist
- ✅ Gestión de direcciones
- ✅ Órdenes completas con tracking
- ✅ Panel de administración completo

### 🔐 Seguridad y Autenticación
- ✅ JWT Authentication + Refresh Tokens
- ✅ Roles de usuario (Admin, Customer)
- ✅ Rate limiting
- ✅ Security headers
- ✅ CORS configurado

### 📊 Calidad y Testing
- ✅ Pruebas automatizadas de backend, frontend y E2E
- ✅ Clean Architecture
- ✅ SOLID principles
- ✅ Repository Pattern + Unit of Work
- ✅ FluentValidation

### 🚀 Infraestructura
- ✅ Health checks
- ✅ Serilog logging con rotación
- ✅ Redis caching
- ✅ Swagger/OpenAPI documentation
- ✅ Background services

---

## 🛠️ Stack Tecnológico

### Backend
- **Framework:** .NET 8 / ASP.NET Core Web API
- **Arquitectura:** Clean Architecture (Domain, Application, Infrastructure, API)
- **ORM:** Entity Framework Core
- **Base de Datos:** SQL Server / LocalDB
- **Caching:** Redis (opcional) + DistributedMemoryCache
- **Autenticación:** JWT Bearer Tokens
- **Validación:** FluentValidation
- **Logging:** Serilog
- **API Documentation:** Swagger/OpenAPI
- **Testing:** xUnit + Moq

### Frontend
- **Framework:** React 19 + TypeScript
- **Build Tool:** Vite
- **State Management:** Redux Toolkit + RTK Query
- **Routing:** React Router
- **Styling:** Tailwind CSS
- **Animations:** Framer Motion
- **Icons:** Lucide React
- **Forms:** React Hook Form
- **Charts:** Recharts
- **Payment:** Stripe y Mercado Pago
- **Notifications:** React Toastify

### DevOps
- **Containerización:** Docker (preparado)
- **CI/CD:** GitHub Actions
- **Source Control:** Git + GitHub

---

## 🏗️ Arquitectura

### Clean Architecture Layers

```
├── Ecommerce.Domain          # Entities, Interfaces, Value Objects
├── Ecommerce.Application     # Services, DTOs, Use Cases
├── Ecommerce.Infrastructure  # Repositories, External Services, Data Access
└── Ecommerce.Api             # Controllers, Middleware, Configuration
```

### Patrones Implementados
- **Repository Pattern:** Abstracción de acceso a datos
- **Unit of Work:** Gestión de transacciones
- **Factory Pattern:** Creación de objetos complejos
- **Strategy Pattern:** Algoritmos intercambiables
- **Dependency Injection:** Inversión de dependencias
- **CQRS:** Separación de lectura/escritura (parcial)

---

## 📦 Requisitos Previos

### Backend
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server LocalDB](https://docs.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb)
- [Redis](https://redis.io/download) (opcional, para producción)
- Git

### Frontend
- [Node.js](https://nodejs.org/) 24 (versión usada por CI)
- [npm](https://www.npmjs.com/) o [yarn](https://yarnpkg.com/)

### Herramientas Opcionales
- [Visual Studio 2022](https://visualstudio.microsoft.com/) o [VS Code](https://code.visualstudio.com/)
- [Postman](https://www.postman.com/) para probar API
- [Docker Desktop](https://www.docker.com/products/docker-desktop) (para contenedores)

---

## 🚀 Instalación

### 1. Clonar el Repositorio

```bash
git clone https://github.com/Sprite135/Urbaniq.git
cd Urbaniq
```

### 2. Instalación del Backend

```bash
cd Backend

# Restaurar dependencias
dotnet restore

# Configurar base de datos (ver sección Configuración)
# Editar Ecommerce.Api/appsettings.LocalDb.json

# Ejecutar migraciones desde la raíz
dotnet ef database update --project Backend/Ecommerce.Infrastructure --startup-project Backend/Ecommerce.Api
```

### 3. Instalación del Frontend

```bash
cd Frontend

# Instalar dependencias
npm install
```

---

## ⚙️ Configuración

### Backend Configuration

#### Base de Datos Local

Editar `Backend/Ecommerce.Api/appsettings.LocalDb.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=UrbaniqDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "Jwt": {
    "Key": "TU_CLAVE_SECRETA_SUPER_LARGA_AQUI",
    "Issuer": "https://localhost:44320",
    "Audience": "https://localhost:44320",
    "ExpirationInMinutes": 60
  },
  "ConnectionStrings": { "Redis": "localhost:6379" },
  "StripeSettings": {
    "SecretKey": "sk_test_tu_clave_stripe",
    "PublishableKey": "pk_test_tu_clave_stripe",
    "WebhookSecret": "whsec_tu_clave_webhook"
  },
  "MercadoPagoSettings": {
    "AccessToken": "APP_USR-tu_access_token_de_prueba",
    "PublicKey": "APP_USR-tu_public_key",
    "WebhookSecret": "tu_firma_secreta_webhook",
    "SandboxMode": true
  }
}
```

#### Variables de Entorno

Para producción, usa variables de entorno o `appsettings.Production.json`:

```bash
# Backend
export ConnectionStrings__DefaultConnection="Server=tu_servidor;Database=UrbaniqDb;..."
export Jwt__Key="tu_clave_secreta"
export StripeSettings__SecretKey="sk_live_tu_clave"
export MercadoPagoSettings__AccessToken="APP_USR-tu_access_token"
export MercadoPagoSettings__PublicKey="APP_USR-tu_public_key"
export MercadoPagoSettings__WebhookSecret="tu_firma_secreta_webhook"
export MercadoPagoSettings__SandboxMode="false"
```

### Frontend Configuration

Crear `Frontend/.env`:

```env
VITE_API_BASE_URL=/api/v1
VITE_SUPPORT_EMAIL=soporte@urbaniq.example
```

---

## 🏃 Ejecución del Proyecto

### Opción 1: Docker (Recomendado - Rápido y Fácil)

#### Requisitos
- Docker Desktop instalado y ejecutándose

#### Ejecución
```bash
# Desde la raíz del proyecto
docker-compose up --build
```

#### Acceder a la Aplicación
- **Frontend:** http://localhost:5173
- **Backend API:** http://localhost:44320
- **Swagger:** http://localhost:44320/swagger

#### Comandos Útiles
```bash
# Ejecutar en background
docker-compose up -d

# Ver logs
docker-compose logs -f

# Detener servicios
docker-compose down

# Detener y eliminar volúmenes (borra base de datos)
docker-compose down -v
```

Para más detalles, ver [DOCKER_SETUP.md](DOCKER_SETUP.md)

### Opción 2: Desarrollo Local

#### Backend (Visual Studio)
1. Abrir `Backend/Urbaniq.sln` en Visual Studio 2022
2. Configurar `Ecommerce.Api` como proyecto de inicio
3. Presionar F5 o "Iniciar"

#### Backend (Terminal)
```bash
cd Backend/Ecommerce.Api
dotnet run
```
Backend estará disponible en: `https://localhost:44320`

#### Frontend
```bash
cd Frontend
npm run dev
```
Frontend estará disponible en: `http://localhost:5173`

---

## 🧪 Testing

### Ejecutar Todos los Tests

```bash
cd Backend
dotnet test
```

### Ejecutar todas las pruebas

```bash
dotnet test Ecommerce.sln
cd Frontend
npm test -- --run --maxWorkers=1
npm run test:e2e
```

### Resultados verificados el 23 de octubre de 2026

- **Backend unitarias:** 116/116 ✅
- **Backend integración:** 21/21 ✅
- **Frontend:** 52/52 en 13 archivos ✅
- **E2E y visuales:** 10/10 en escritorio y móvil ✅
- **Compilación frontend y backend:** ✅
- **ESLint:** ✅
- **Imágenes publicadas:** 144/144 responden correctamente ✅

---

## � CI/CD Pipeline

El proyecto incluye un pipeline de CI/CD automatizado con GitHub Actions.

### Jobs del Pipeline

#### 1. Build and Test
- ✅ Restaura dependencias .NET
- ✅ Compila backend y frontend
- ✅ Ejecuta pruebas de backend y frontend
- ✅ Ejecuta ESLint y verifica que el frontend quede incluido en el paquete publicado
- ✅ Sube artefactos de build

#### 2. Docker Build (Solo en main)
- ✅ Construye imágenes Docker
- ✅ Publica en Docker Hub
- ✅ Tags con version y SHA

#### 3. Deploy (Solo en main)
- ✅ Despliegue a producción
- ✅ Health checks

### Configuración

Para activar el pipeline completo:

1. **Configurar Secrets en GitHub:**
   - `DOCKER_USERNAME`: Tu usuario de Docker Hub
   - `DOCKER_PASSWORD`: Tu contraseña de Docker Hub

2. **Ejecutar Pipeline:**
   - Push a `main` → Build + Test + Docker + Deploy
   - Push a `develop` → Build + Test
   - Pull Request → Build + Test

### Monitoreo

Ver el status del pipeline en:
- GitHub Actions tab del repositorio
- Pull Request checks
- Email notifications

Para más detalles, ver [CI_CD_SETUP.md](CI_CD_SETUP.md)

---

## �📁 Estructura del Proyecto

```
Urbaniq/
├── Backend/
│   ├── Ecommerce.Domain/           # Entities, Interfaces
│   ├── Ecommerce.Application/      # Services, DTOs
│   ├── Ecommerce.Infrastructure/   # Repositories, Data Access
│   ├── Ecommerce.Api/             # Controllers, Middleware
│   ├── Ecommerce.Domain.Tests/     # Unit tests de dominio
│   ├── Ecommerce.Application.Tests/# Tests de servicios
│   ├── Ecommerce.Infrastructure.Tests/# Tests de infraestructura
│   ├── Ecommerce.Api.Tests/       # Integration tests de API
│   └── Urbaniq.sln                # Solution file
├── Frontend/
│   ├── src/
│   │   ├── app/                   # Redux store, API slices
│   │   ├── features/              # Feature modules
│   │   ├── layouts/               # Layout components
│   │   ├── components/            # Shared components
│   │   └── main.tsx               # Entry point
│   ├── public/                    # Static assets
│   ├── package.json
│   └── vite.config.ts
└── README.md
```

---

## 🚀 Despliegue

### Backend (Azure App Service)

```bash
# Build para producción
dotnet publish -c Release -o ./publish

# Deploy a Azure
az webapp up --resource-group UrbaniqRG --name urbaniq-api --sku F1
```

### Frontend (Vercel/Netlify)

```bash
# Build para producción
cd Frontend
npm run build

# Deploy a Vercel
vercel --prod
```

### Docker Compose (Producción)

```yaml
version: '3.8'
services:
  backend:
    build: ./Backend
    ports:
      - "44320:44320"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
    depends_on:
      - db
      - redis

  frontend:
    build: ./Frontend
    ports:
      - "5173:5173"
    depends_on:
      - backend

  db:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      - ACCEPT_EULA=Y
      - SA_PASSWORD=YourPassword123

  redis:
    image: redis:alpine
    ports:
      - "6379:6379"
```

---

## 🤝 Contribución

Las contribuciones son bienvenidas. Por favor:

1. Fork el proyecto
2. Crea una rama para tu feature (`git checkout -b feature/AmazingFeature`)
3. Commit tus cambios (`git commit -m 'Add some AmazingFeature'`)
4. Push a la rama (`git push origin feature/AmazingFeature`)
5. Abre un Pull Request

---

## 📝 Credenciales de Desarrollo

Estas credenciales son ficticias y se usan únicamente en la demostración local.

### Admin de demostración local
- **Email:** admin@urbaniq.example
- **Password:** DemoUrbaniq#2026!

### Base de Datos Local
- **Server:** (localdb)\mssqllocaldb
- **Database:** EcommerceDb
- **Authentication:** Windows Authentication

---

## 📄 Licencia

Este proyecto es para propósitos educativos y de portafolio.

---

## 👨‍💻 Autor

**Desarrollado por:** [Tu Nombre]

**LinkedIn:** [Tu LinkedIn]
**GitHub:** [Sprite135](https://github.com/Sprite135)

---

## 🎓 Propósito del Proyecto

Este proyecto fue desarrollado como:
- ✅ Portafolio profesional para posiciones junior en Perú
- ✅ Demostración de habilidades técnicas en .NET y React
- ✅ Proyecto académico para presentación universitaria
- ✅ Ejemplo de Clean Architecture y mejores prácticas

---

## 📞 Soporte

Para preguntas o soporte:
- Abre un issue en GitHub
- Contacta por LinkedIn
- Email: [tu-email@ejemplo.com]

---

## 🙏 Agradecimientos

- Microsoft por .NET y ASP.NET Core
- React community por las herramientas modernas
- Open source community por las librerías utilizadas

---

**Última actualización:** Septiembre 2026


## Integridad y funciones del catálogo — 29/11/2026

La base local conserva 22 tablas funcionales. La migración `AlignRelationsAndCatalogFeatures` agrega relaciones de CouponUsers con Users/Orders y de Coupons con AutoCouponRules y su destinatario. El modelo actual tiene 32 claves foráneas. También se aplicó la migración pendiente PreserveHistoricalOrderReferences: los pedidos conservan sus snapshots y sus referencias históricas son opcionales. No se eliminaron tablas ni registros comerciales.

Las imágenes principales existentes se incorporan a ProductImages cuando el producto todavía no tiene galería. Las rutas permanecen iguales. Las especificaciones de PcSpecifications se consultan en el detalle público y se editan en el formulario de producto, con formato `Nombre: valor`, una por línea. Omitir SpecificationsJson en una petición existente conserva sus datos; enviar `{}` permite vaciarlos.

En Administración → Cupones se pueden seleccionar productos incluidos y excluidos y administrar beneficios automáticos. Un carrito que contenga un producto excluido no puede utilizar ese cupón. Las reglas admiten primera compra (sin compras pagadas), evento con fechas y monto mínimo del carrito calculado en el servidor. El cliente solicita sus beneficios mediante POST desde Cupones disponibles. Cada regla emite como máximo un beneficio por cuenta; el código queda vinculado a su destinatario y un índice único protege las solicitudes simultáneas. Cumpleaños, referidos y abandono de carrito se rechazan porque todavía no existen datos y procesos suficientes para verificarlos. No se generan promociones de demostración durante la migración.

AuditLogs y OutboxEmails mantienen su independencia intencional. No necesitan claves foráneas artificiales para registrar cambios genéricos o procesar correos.

La migración se comprobó en una copia de SQL Server antes de aplicarla a la base de desarrollo. La solución incluye pruebas de exclusiones, emisión de beneficios y especificaciones.

El verificador `tools/DatabaseVerification` solo acepta una copia restaurada denominada Urbaniq_IntegrityTests, nunca EcommerceDb. Sus casos revierten o retiran sus fixtures. Las suites habituales permanecen en `tests/Ecommerce.UnitTests` y `tests/Ecommerce.IntegrationTests`.

Para reiniciar sin cargar datos de demostración se pueden pasar `--Database:SeedDemoCatalog=false --Database:SeedAdmin=false`. Estas opciones explícitas ahora se respetan también en Development; el comportamiento predeterminado de los perfiles se conserva.
