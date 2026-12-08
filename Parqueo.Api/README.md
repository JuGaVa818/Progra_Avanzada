# API del sistema de parqueo

La API publica estadísticas horarias de los ingresos o las salidas de vehículos
de un parqueo en una fecha específica, y emite notificaciones SignalR después de
registrar movimientos. Utiliza las tablas PRQ existentes en PostgreSQL.

## Configuración local

Desde la raíz del repositorio, configure la cadena sin guardarla en Git:

```powershell
dotnet user-secrets set "ConnectionStrings:Parqueo" "Host=<servidor>;Port=5432;Database=<base>;Username=<usuario>;Password=<contraseña>;SSL Mode=Require;Trust Server Certificate=true" --project Parqueo.Api\Parqueo.Api.csproj
dotnet run --project Parqueo.Api\Parqueo.Api.csproj
```

La base debe contener las tablas `PRQ_Automoviles`, `PRQ_Parqueo` y
`PRQ_Ingreso_Automoviles`.

## Consulta de estadísticas

```text
GET /api/parqueos/{idParqueo}/estadisticas?fecha=yyyy-MM-dd&movimiento=ingresos
GET /api/parqueos/{idParqueo}/estadisticas?fecha=yyyy-MM-dd&movimiento=salidas
GET /api/parqueos/{idParqueo}/estadisticas/monitoreo?fecha=yyyy-MM-dd&movimiento=ingresos
```

Por ejemplo:

```text
GET /api/parqueos/1/estadisticas?fecha=2026-10-01&movimiento=ingresos
```

La respuesta contiene los conteos de las 24 horas, de `00` a `23`; las horas
sin movimientos tienen cantidad cero. `ingresos` agrupa por hora de entrada y
`salidas` por hora de salida. La API responde `400` si los parámetros no son
válidos y `404` si el parqueo no existe.

El endpoint `monitoreo` devuelve, para cada hora, el total y los conteos de
sedán, 4x4 y otros tipos. El total siempre coincide con la suma de las categorías.
También se publican `GET /api/parqueos/provincias` y
`GET /api/parqueos?provincia=<nombre>` para los filtros del MVC.

## SignalR y registro de movimientos

El hub se publica en `/hubs/monitoreo`. Los clientes invocan
`UnirseAlParqueo(idParqueo)` para recibir el evento `MovimientoActualizado`
del parqueo elegido. La API envía el evento luego de que se guarda un nuevo
ingreso:

```text
POST /api/ingresos
{ "idParqueo": 1, "idAutomovil": 1, "fechaHoraEntrada": "2026-10-01T07:15:00" }
```

Y después de registrar la salida:

```text
PUT /api/ingresos/{consecutivo}/salida
{ "fechaHoraSalida": "2026-10-01T10:45:00" }
```

El evento contiene el parqueo, la fecha y el movimiento (`ingresos` o `salidas`).
El origen MVC local está permitido por CORS; en otros entornos agregue su origen
en `Cors:MvcOrigins`. La vista e instrucciones de ejecución están en
[Parqueo.Mvc](../Parqueo.Mvc/README.md).
