# Frontend de Urbaniq

La interfaz de Urbaniq está hecha con React y TypeScript. En `src/features` están el catálogo, el carrito, el checkout y las pantallas de administración.

## Desarrollo local

Inicia la API con el perfil **http** para que escuche en el puerto 5215. La configuración de Vite redirige las peticiones a ese puerto durante el desarrollo. Consulta la [configuración de la API y de LocalDB](../README.md#ejecutarlo-en-windows).

Desde la carpeta `Frontend`:

```powershell
npm ci
npm run dev
```

Abre [Urbaniq en Vite](http://localhost:5173). Para compilar la interfaz o ejecutar sus pruebas:

```powershell
npm run build
npm test
```

La compilación se guarda en `dist`. La API puede servir esos archivos según los pasos del [README principal](../README.md).
