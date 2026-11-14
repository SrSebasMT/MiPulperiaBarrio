# Mi Pulpería de Barrio

Aplicación del primer entregable del curso Programación Avanzada. Usa C#, ASP.NET Core MVC, jQuery y PostgreSQL local.

## Ejecutar en Windows

1. Compruebe que PostgreSQL esté iniciado en `127.0.0.1:5432`. Si la base todavía no existe, ejecute `01_crear_base.sql` de la carpeta vecina `Scripts` conectado a `postgres`. En `mi_pulperia_barrio`, ejecute los archivos `02` a `05` en orden. Si ya los ejecutó, use la base existente.
2. Desde esta carpeta, guarde la contraseña con Secret Manager. Sustituya el ejemplo por la contraseña que usa para conectarse en Visual. El archivo de configuración contiene los demás parámetros de la conexión.

   ```powershell
   dotnet user-secrets set "PostgreSQL:Password" "SU_CONTRASEÑA" --project .\MiPulperiaBarrio.Web
   ```

3. Abra `MiPulperiaBarrio.slnx` en Visual Studio, seleccione `MiPulperiaBarrio.Web` como proyecto de inicio y ejecute el perfil **Mi Pulpería de Barrio**. También puede iniciar la aplicación con `dotnet run --project .\MiPulperiaBarrio.Web` y abrir `http://localhost:5168`. Se requiere el SDK de .NET 10.

Si Visual Studio muestra `MSB3026` u otro error de copia de DLL, detenga la instancia previa de la aplicación antes de recompilar. Use **Mayús+F5** si la ejecutó desde Visual Studio o **Ctrl+C** en la terminal donde ejecutó `dotnet run`.

Puede reemplazar la cadena completa con la variable de entorno `ConnectionStrings__Pulperia` si su instalación usa otro puerto, usuario o nombre de base.

## Capas

- **Web** contiene los controladores, vistas Razor y jQuery.
- **Model** contiene los datos de catálogos y consultas.
- **BusinessLogic** valida y normaliza los datos. Sus contratos están en **BusinessLogic.Interface**.
- **DataAccess** contiene los repositorios y el contexto PostgreSQL basado en Npgsql. Sus contratos están en **DataAccess.Interface**.

## Módulos del primer entregable

- **Sucursales, clientes y productos** permiten buscar, registrar, editar, desactivar y reactivar registros. Los productos almacenan atributos variables como objetos JSONB.
- **Inventario** consulta existencias disponibles y reservadas por producto y sucursal.
- **Reservas** consulta el historial en orden descendente y muestra el estado y si se concretó la compra.
- El diagrama está en la carpeta vecina `Primer avance`. PostgreSQL conserva las restricciones y los disparadores definidos en el esquema.
