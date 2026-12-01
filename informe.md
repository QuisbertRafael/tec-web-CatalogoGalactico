# Informe EC4 — Catálogo Galáctico

## 1. Seguridad

| Riesgo en la API original | Corrección implementada |
|---|---|
| Operaciones de escritura públicas en personajes, cartas y eventos. | Se agregó `[Authorize]` a las escrituras y se restringió la eliminación de personajes y cartas al administrador. |
| Listado público de usuarios con correos descifrados. | `GET /usuarios` y `POST /usuarios` quedaron restringidos al rol `Administrador`. |
| Consulta o eliminación de perfiles ajenos sin comprobar su dueño. | `PuedeAcceder` compara el ID del recurso con el claim `NameIdentifier`, o permite el acceso al administrador. |

La contraseña se almacena como hash mediante `PasswordHasher<Usuario>` y el correo se cifra con AES-GCM. Las claves y la conexión se obtienen de la configuración externa, no de `appsettings.json`.

## 2. Autenticación y autorización

`POST /auth/login` verifica el hash y devuelve un JWT firmado con ID, nombre, rol y expiración de 60 minutos. El middleware valida firma, emisor, audiencia y vigencia. El login admite cinco solicitudes por minuto por IP; CORS permite el origen definido en `Cors:Origen`.

| Prueba | Sin token | Usuario común | Administrador |
|---|---|---|---|
| GET /usuarios | 401 esperado | 403 registrado¹ | 200 esperado |
| GET /usuarios/{id propio} | 401 esperado | 200 esperado | 200 esperado |
| GET /usuarios/{id ajeno} | 401 esperado | 403 esperado | 200 esperado |

¹ El log muestra el 403 de `/usuarios`; debe conservarse la evidencia del rol utilizado. Los demás valores son expectativas de la política, no resultados registrados en el fragmento disponible. El login devolvió 401 a las 09:05:45 y 200 a las 09:05:53. Pendiente documentar las pruebas restantes, incluido el 429 y CORS.

## 3. Logs y errores

Serilog escribe en consola y en `logs/catalogo-*.log`, con rotación diaria y retención de siete archivos. `logs/` se excluye de Git. El middleware registra método, ruta, estado, duración y huella SHA-256 derivada de IP y User-Agent.

Fragmento real del 1 de diciembre de 2026 (huella abreviada):

```text
09:06:17 [INF] [CID:b3992745247c4bd68c85c225a0bba8d7] Inicio GET /usuarios Huella=86F0C218...
09:06:18 [WRN] [CID:b3992745247c4bd68c85c225a0bba8d7] Acceso denegado al recurso /usuarios
09:06:18 [WRN] [CID:b3992745247c4bd68c85c225a0bba8d7] Fin GET /usuarios Estado=403 Duracion=35ms Huella=86F0C218...
```

`INF` identifica el inicio y `WRN` la denegación. El CID relaciona los tres registros de la misma petición. El estado 403 indica falta de permisos; el tiempo total fue de 35 ms. La huella permite relacionar solicitudes de un cliente aproximado.

A las 09:08:00, `/prueba-error` produjo un 500 en 117 ms (CID `415fffd425484e6c9c15f3335c9d9aed`). La excepción y su pila quedaron registradas en el servidor. El código de `ExceptionMiddleware` devuelve `ProblemDetails` genérico con el CID; falta adjuntar la respuesta HTTP obtenida. La ruta de prueba debe eliminarse tras verificarla.

## 4. Docker y Render

- Dockerfile y Docker Compose: pendientes de implementación y prueba.
- Imagen pública Docker Hub: pendiente.
- URL de Render y resultado de `/health`: pendientes.
- CORS en Docker y Render: pendiente de comprobar.

## 5. Limitaciones

La API funciona localmente según los logs proporcionados. El despliegue y las pruebas pendientes se documentarán con resultados reales; todavía no se ha comprobado la conexión a MySQL desde Render. Se identificó también la advertencia NU1902 de MySqlConnector 2.4.0; queda pendiente actualizar y verificar la dependencia.
