# Informe EC4 — Catálogo Galáctico

## 1. Seguridad

| Riesgo en la API original | Corrección implementada |
|---|---|
| Operaciones de escritura públicas en personajes, cartas y eventos. | Se agregó `[Authorize]` a las escrituras y se restringió la eliminación de personajes y cartas al administrador. |
| Listado público de usuarios con correos descifrados. | `GET /usuarios` y `POST /usuarios` quedaron restringidos al rol `Administrador`. |
| Consulta o eliminación de perfiles ajenos sin comprobar su dueño. | `PuedeAcceder` compara el ID del recurso con el claim `NameIdentifier`, o permite el acceso al administrador. |

La contraseña se almacena como hash mediante `PasswordHasher<Usuario>` y el correo se cifra con AES-GCM. Las claves y la conexión se obtienen de Secret Manager en desarrollo y de variables de entorno en Docker y Render, evitando almacenar secretos en el código fuente.

## 2. Autenticación y autorización

`POST /auth/login` verifica el hash y devuelve un JWT firmado con ID, nombre, rol y expiración de 60 minutos. El middleware valida firma, emisor, audiencia y vigencia.

El login admite cinco solicitudes por minuto por IP. CORS permite únicamente el origen definido en `Cors:Origen`, configurable en los distintos entornos de ejecución.

| Prueba | Sin token | Usuario común | Administrador |
|---|---|---|---|
| GET /usuarios | 401 esperado | 403 registrado | 200 esperado |
| GET /usuarios/{id propio} | 401 esperado | 200 esperado | 200 esperado |
| GET /usuarios/{id ajeno} | 401 esperado | 403 esperado | 200 esperado |

El login devolvió 401 a las 09:05:45 ante credenciales incorrectas y 200 a las 09:05:53 ante credenciales válidas. También se registró una respuesta 403 al intentar acceder a un recurso restringido.

Los valores marcados como esperados corresponden a las políticas implementadas y quedan pendientes de documentación mediante evidencias individuales.

## 3. Logs y errores

Serilog escribe en consola y en `logs/catalogo-*.log`, con rotación diaria y retención de siete archivos. La carpeta `logs/` se excluye de Git.

El middleware registra método, ruta, estado HTTP, duración, identificador de correlación y huella SHA-256 derivada de IP y User-Agent.

Fragmento real del 1 de diciembre de 2026 (huella abreviada):

```text
09:06:17 [INF] [CID:b3992745247c4bd68c85c225a0bba8d7] Inicio GET /usuarios Huella=86F0C218...
09:06:18 [WRN] [CID:b3992745247c4bd68c85c225a0bba8d7] Acceso denegado al recurso /usuarios
09:06:18 [WRN] [CID:b3992745247c4bd68c85c225a0bba8d7] Fin GET /usuarios Estado=403 Duracion=35ms Huella=86F0C218...
```

`INF` identifica el inicio de la petición y `WRN` la denegación. El CID relaciona los tres registros de una misma solicitud. El estado 403 indica falta de permisos y la duración total fue de 35 ms. La huella permite relacionar aproximadamente las solicitudes de un cliente.

A las 09:08:00, `/prueba-error` produjo una respuesta 500 en 117 ms, con CID `415fffd425484e6c9c15f3335c9d9aed`.

La excepción y su pila quedaron registradas en el servidor. `ExceptionMiddleware` está configurado para devolver un `ProblemDetails` genérico con el CID, sin exponer la pila de llamadas al cliente.

Después de la prueba se eliminó el endpoint temporal.

## 4. Docker y Render

Se implementó un Dockerfile de dos etapas utilizando el SDK de .NET 10 para compilar y el Runtime de ASP.NET Core 10 para ejecutar la aplicación.

Se agregó `.dockerignore` para excluir archivos innecesarios, logs y secretos. Las variables de entorno se gestionan mediante `.env`, excluido de Git, y `.env.example` como plantilla de configuración.

Docker Compose permite ejecutar conjuntamente la API y MySQL 8.0, utilizando una red interna, volúmenes persistentes y una comprobación de disponibilidad de MySQL antes de iniciar la API.

Se configuraron migraciones automáticas para crear las tablas antes de inicializar el administrador, además de un puerto dinámico y el endpoint `/health`.

### Resultados del despliegue

| Componente | Resultado |
|---|---|
| Construcción de imagen Docker | Exitosa |
| Arquitectura | linux/amd64 |
| Docker Compose | Funcionando |
| MySQL local en Docker | Healthy |
| Swagger en Docker | Funcionando en localhost:8080 |
| Health Check local | 200 OK — Healthy |
| Publicación en Docker Hub | Exitosa |
| MySQL en Railway | Online |
| Despliegue en Render | Deploy succeeded — Live |
| Health Check en Render | 200 OK — Healthy |

### Enlaces

- Imagen pública: `quisbertrafael1411/catalogo-galactico-ucb-tecweb:1.0`
- Docker Hub: https://hub.docker.com/r/quisbertrafael1411/catalogo-galactico-ucb-tecweb
- API en Render: https://catalogo-galactico-ucb-tecweb-1-0.onrender.com/
- Swagger: https://catalogo-galactico-ucb-tecweb-1-0.onrender.com/swagger
- Health Check: https://catalogo-galactico-ucb-tecweb-1-0.onrender.com/health

La base de datos MySQL se encuentra alojada en Railway y la API en Render. La conexión se configura mediante variables de entorno, sin incluir credenciales en la imagen pública.

## 5. Limitaciones y dificultades

Durante la implementación se presentaron problemas con Docker Engine, la configuración de la cadena de conexión y la ausencia inicial de tablas en MySQL.

Estos problemas se solucionaron iniciando Docker Desktop, utilizando `ConnectionStrings__DefaultConnection` como variable de entorno, configurando `Server=db` en Docker Compose y ejecutando las migraciones antes de inicializar el administrador.

La API se encuentra desplegada correctamente y el endpoint `/health` responde con estado 200 tanto en Docker local como en Render.

Queda pendiente documentar individualmente las pruebas de autorización restantes, Rate Limiting (429), CORS en los distintos entornos, el cuerpo HTTP de ProblemDetails y las operaciones del catálogo contra MySQL en Railway.

También se identificó la advertencia NU1902 de MySqlConnector 2.4.0, cuya actualización debe verificarse.

La instancia gratuita de Render puede suspenderse por inactividad, generando una demora en la primera solicitud.