# Cómo ejecutar el backend

## Requisitos
- .NET SDK 11
- SQL Server LocalDB (incluido con Visual Studio). La conexión de desarrollo apunta a `(localdb)\MSSQLLocalDB`.

## Comandos

Desde PowerShell, en la raíz del backend:

```powershell
cd "C:\Users\Oswaldo\Documents\Proyectos\Equisigner - Seneca\equisigner - Backend"
dotnet dev-certs https --trust
dotnet run --project src/Equisigner.Api --launch-profile https
```

`dotnet dev-certs https --trust` solo hace falta la primera vez.

## Qué ocurre al arrancar
- La API queda en `https://localhost:7164` (también `http://localhost:5264`) y Swagger se abre solo.
- En Development crea la base `Equisigner` en LocalDB, aplica las migraciones y siembra datos de prueba: el administrador `admin@equisigner.example` y 12 solicitudes de ejemplo.
- Para detenerla, pulsa `Ctrl+C` en la terminal.

## Si LocalDB no está disponible
La API arranca igual, pero los endpoints que usan la base de datos devuelven error.

## Pruebas

```powershell
dotnet test Equisigner.slnx
```
