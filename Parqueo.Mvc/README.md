# Monitoreo MVC de parqueos

Aplicación ASP.NET Core MVC que presenta las estadísticas horarias de Parqueo.Api
y escucha sus notificaciones SignalR. El módulo usa las tablas PRQ existentes;
no crea ni modifica tablas.

## Iniciar localmente

Configure `ConnectionStrings:Parqueo` en User Secrets del proyecto `Parqueo.Api`
como se indica en su README. Inicie API y MVC en terminales separadas desde la
raíz del repositorio:

```powershell
dotnet run --project Parqueo.Api\Parqueo.Api.csproj --urls http://localhost:5098
dotnet run --project Parqueo.Mvc\Parqueo.Mvc.csproj --urls http://localhost:5180
```

Abra `http://localhost:5180`. Si la API está en otra dirección, ajuste
`ParqueoApi:BaseUrl` y `ParqueoApi:HubUrl` en `appsettings.json`, y autorice el
origen MVC en `Cors:MvcOrigins` de la API.

## Uso y actualización en tiempo real

Seleccione provincia, parqueo, fecha y entradas o salidas. **Consultar** muestra
cuatro gráficas de líneas: total, sedán, 4x4 y otros. Cada desglose se presenta
junto con la serie total para permitir compararlos. Las categorías de tipo se
clasifican con base en el valor de `PRQ_Automoviles.tipo`; los tipos distintos
de sedán y 4x4 se agrupan como otros.

Al consultar el día actual, el navegador se une por SignalR al grupo del parqueo.
Cuando Parqueo.Api registra un ingreso o una salida, notifica el movimiento y el
panel vuelve a consultar automáticamente las estadísticas correspondientes.
