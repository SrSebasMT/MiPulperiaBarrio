# Mi Pulpería de Barrio

Aplicación del curso Programación Avanzada. Usa C#, ASP.NET Core MVC, jQuery y PostgreSQL hospedado.

## Actualizar la base del curso

Con la conexión `user_06`, ejecute `Scripts/Azure/08_reservas_demo.sql` en `advanced_programming` después de tener aplicada la migración `07_reglas_finales.sql`. La vigencia inicial es de 15 segundos para cada producto y se edita desde Productos. Las reservas ya creadas conservan su fecha de vencimiento.

El proceso automático usa la conexión existente `ConnectionStrings__Pulperia`. PostgreSQL rechaza el cambio directo de estado a `CANCELADO`. El sistema ejecuta la rutina de vencimientos, que procesa únicamente reservas pendientes vencidas. Una sesión SQL con los mismos permisos de la aplicación también puede llamar esa rutina.

## Ejecutar en Windows

Con el SDK de .NET 10, abra `MiPulperiaBarrio.slnx` en Visual Studio y elija `MiPulperiaBarrio.Web` como proyecto de inicio. También puede ejecutar `dotnet run --project .\MiPulperiaBarrio.Web` desde esta carpeta y abrir `http://localhost:5168`.

## Capas

- **Web** contiene los controladores, vistas Razor y jQuery.
- **Model** contiene los datos de catálogos y consultas.
- **BusinessLogic** valida y normaliza los datos. Sus contratos están en **BusinessLogic.Interface**.
- **DataAccess** contiene los repositorios y el contexto PostgreSQL basado en Npgsql. Sus contratos están en **DataAccess.Interface**.

## Módulos del primer entregable

- **Sucursales, clientes y productos** permiten buscar, registrar, editar, desactivar y reactivar registros. Los productos almacenan atributos variables como objetos JSONB.
- **Inventario** consulta existencias disponibles y reservadas. El detalle del producto incluye las sucursales donde todavía tiene cero unidades.
- **Reservas** consulta el historial en orden descendente y muestra el estado y si se concretó la compra.
- El diagrama está en la carpeta vecina `Primer avance`. PostgreSQL conserva las restricciones y los disparadores definidos en el esquema.

## Reglas de reserva

- Una reserva debe dejar en su sucursal al menos la existencia mínima configurada para el producto.
- Tres reservas vencidas en las últimas 24 horas desde la última compra bloquean nuevas reservas hasta 5 minutos después del vencimiento más reciente. PostgreSQL calcula el bloqueo con el historial y Polly aplica el circuito del cliente. Una compra posterior reinicia el conteo y las compras de reservas vigentes siguen disponibles durante el bloqueo.
- Reservas muestra cuánto tiempo queda para comprar. Al vencer, la tabla consulta el estado hasta que PostgreSQL confirma la cancelación. El proceso automático revisa los vencimientos cada 2 segundos mientras la aplicación está en ejecución.
