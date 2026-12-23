# Urbaniq

Urbaniq es una tienda de componentes de computadora que uso como proyecto de portafolio. La tienda permite buscar productos, consultar el stock por variante y hacer un pedido. Desde el panel de administración se pueden gestionar el catálogo, el inventario y los pedidos.

Sebastian Cumpa · [Perfil de GitHub](https://github.com/Sprite135)

![Catálogo de Urbaniq con filtros de productos](docs/screenshots/urbaniq-catalogo.jpg)

## Qué puedes probar

1. Abre el catálogo y elige una variante de un producto.
2. Agrégala al carrito y completa el checkout. Los pagos y comprobantes de este proyecto son de demostración.
3. Abre el pedido en el panel de administración. Puedes comprobar qué productos se compraron, cuántas unidades y a qué precio.

## Cómo se guarda un pedido

`Orders` guarda los datos generales de la compra. `OrderItems` contiene las líneas del pedido y se relaciona con `Orders` mediante `OrderId`. Cada línea guarda la cantidad y el precio unitario al momento de comprar. Si luego cambia el precio del catálogo, el pedido conserva su importe original.

En el checkout, el backend revisa el stock y calcula el total con los precios de la base de datos. El pedido, sus líneas y el cambio de inventario se guardan dentro de una transacción de SQL Server.

Esta versión añade claves foráneas para relacionar el uso de un cupón con su usuario y su pedido. También permite editar las especificaciones del producto y gestionar exclusiones y beneficios desde el panel de cupones.

## Estructura del proyecto

El frontend usa React y TypeScript. La API usa C# y ASP.NET Core sobre .NET 8. Entity Framework Core se encarga del acceso a SQL Server.

| Carpeta | Qué contiene |
| --- | --- |
| `Frontend` | Catálogo, carrito, checkout y panel de administración. |
| `Backend/Ecommerce.Api` | Endpoints, autenticación y configuración de la API. |
| `Backend/Ecommerce.Application` | Servicios de pedidos, catálogo y otros casos de uso. |
| `Backend/Ecommerce.Domain` | Entidades como `Order`, `OrderItem` y `Product`. |
| `Backend/Ecommerce.Infrastructure` | Contexto de EF Core, configuración de tablas, migraciones e integraciones. |

## Ejecutarlo en Windows

Necesitas el SDK de .NET 8, SQL Server LocalDB, Node.js 24, npm y la herramienta `dotnet-ef` de la serie 8. Ejecuta los comandos desde la raíz del repositorio.

```powershell
$urbaniqJwtKey = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
dotnet user-secrets set "Jwt:Key" $urbaniqJwtKey --project Backend/Ecommerce.Api
dotnet user-secrets set "Jwt:Issuer" "https://localhost:7078" --project Backend/Ecommerce.Api
dotnet user-secrets set "Jwt:Audience" "https://localhost:7078" --project Backend/Ecommerce.Api
dotnet ef database update --project Backend/Ecommerce.Infrastructure --startup-project Backend/Ecommerce.Api
npm --prefix Frontend ci
npm --prefix Frontend run build
dotnet run --project Backend/Ecommerce.Api --launch-profile https
```

Abre [la tienda local](https://localhost:7078). La API puede servir la interfaz compilada desde `Frontend/dist`. Para ejecutarla con Visual Studio, abre `Ecommerce.sln`, selecciona `Ecommerce.Api` como proyecto de inicio y usa el perfil **https**.

El perfil local apunta a `(localdb)\MSSQLLocalDB` y a la base `EcommerceDb`. Puedes conectarte con autenticación de Windows para consultar las tablas en SSMS. El correo y las pasarelas requieren su propia configuración cuando quieras probar esas integraciones.

## Pruebas y referencias

```powershell
dotnet test Ecommerce.sln
dotnet test tests/Ecommerce.IntegrationTests/Ecommerce.IntegrationTests.csproj
npm --prefix Frontend test
```

- [Guía de pruebas](GUIA_PRUEBAS.md)
- [Ejecución con Docker](DOCKER_SETUP.md)
- [Respaldo de base de datos](BACKUP_SETUP.md)
- [Demostración de Yape y Plin](YAPE_PLIN_DEMO_GUIDE.md)

## Licencia

Distribuido bajo la licencia MIT. Ver [LICENSE](LICENSE).

Las marcas, nombres comerciales e imágenes de productos de terceros que aparecen en el catálogo de demostración pertenecen a sus respectivos propietarios y se usan únicamente con fines educativos.
