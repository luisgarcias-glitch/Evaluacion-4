# Informe Técnico – Evaluación Continua 4 (Catálogo Galáctico API)

## Parte 1. Seguridad

### Tres riesgos identificados en la API original
1. **Rutas expuestas sin autenticación ni autorización:** Ningún controlador (`/personajes`, `/eventos`, `/cartas`, `/habilidades`, `/usuarios`) exigía token JWT (`[Authorize]`), permitiendo operaciones anónimas de lectura, modificación y borrado.
2. **Ausencia de control de propiedad (ownership) y roles:** La entidad `Usuario` carecía de rol (`Administrador` vs `Editor`) y `Personaje` no registraba su creador (`UsuarioId`), permitiendo editar o eliminar recursos de otros usuarios.
3. **Cifrado de teléfono deshabilitado, CORS fijo en código y falta de rate limiting:** `TelefonoCifradoHabilitado` estaba en `false` en `AppDbContext.cs`, el origen CORS estaba fijo en `Program.cs` y el login no limitaba intentos contra fuerza bruta.

### Correcciones implementadas
- **Autenticación JWT y roles (`[Authorize]` / `[Authorize(Roles = "Administrador")]`):** Se protegieron todos los controladores con `[Authorize]` y se restringieron operaciones administrativas (`/habilidades` escritura, `/eventos` creación/edición/simulación, `/usuarios` listado/creación/borrado y `/diagnostico/error`) al rol `Administrador`.
- **Ownership en `Personaje`:** Se añadió `Personaje.UsuarioId` (FK hacia `Usuarios`). Al crear un personaje se asigna automáticamente al `sub` del token, y en `GET /personajes/{id}`, `GET /personajes/{id}/con-card`, `PUT /personajes/{id}` y `DELETE /personajes/{id}` solo el propietario o un `Administrador` tiene acceso (devolviendo `403 Forbidden` en caso contrario).
- **Cifrado activo, CORS configurable y Rate Limiting:** Se habilitó `TelefonoCifradoHabilitado = true` con `ValueConverter` AES-256-GCM, se leyó `Cors:Origenes` desde configuración (`Cors__Origenes__0` en Docker/Render) y se limitó `POST /auth/login` a 5 peticiones/minuto por IP.

---

## Parte 2. Pruebas de Autenticación y Autorización

| Escenario | Petición probada | Código HTTP | Respuesta recibida |
|---|---|---|---|
| **Sin token** | `POST /personajes` | `401 Unauthorized` | Rechazada por el esquema `Bearer` antes de ejecutar el controlador. |
| **Token usuario común (`Editor`)** | `POST /habilidades` | `403 Forbidden` | Denegada por requerir rol `Administrador`; registrada como `Warning` en Serilog. |
| **Token usuario común (`Editor`)** | `PUT /personajes/{idAjeno}` | `403 Forbidden` | Denegada por `ValidarPropietarioOAdmin` al pertenecer a otro usuario. |
| **Token `Administrador`** | `POST /habilidades` | `201 Created` | Habilidad creada y devuelta en formato JSON. |

---

## Parte 3. Logs y Manejo Global de Errores

### Fragmento de log comentado (`logs/catalogo-YYYYMMDD.log`)
```text
2026-12-01 11:30:14.218 WRN cid=a4f91c02 ip=127.0.0.1 ua=[curl/8.7.1] huella=9e4b12d0a811 Acceso denegado (403) al recurso POST /habilidades en 12 ms (usuario 2)
```
- `2026-12-01 11:30:14.218`: Marca temporal exacta de finalización de la solicitud.
- `WRN`: Nivel `Warning` emitido por `ContextoPeticionMiddleware` al detectar una respuesta `403`.
- `cid=a4f91c02`: Identificador de correlación único propagado en el log y en la cabecera `X-Correlation-Id`.
- `ip=127.0.0.1` y `ua=[curl/8.7.1]`: Dirección IP real del cliente (respetando `ForwardedHeaders`) y agente de usuario.
- `huella=9e4b12d0a811`: Hash SHA-256 truncado de `ip|UserAgent` para rastrear sesiones del cliente.
- `Acceso denegado (403) al recurso POST /habilidades en 12 ms (usuario 2)`: Recurso solicitado, tiempo de respuesta en milisegundos y `sub` del usuario autenticado.

Ante excepciones inesperadas (`500`), `ManejadorGlobalExcepciones` guarda el detalle completo con pila en Serilog y responde `ProblemDetails` únicamente con `status`, `title` y `correlationId`.

---

## Parte 4. Docker y Render

- **Imagen pública en Docker Hub:** `<TU_USUARIO_DOCKERHUB>/catalogo-galactico-api:1.0`
- **URL del servicio en Render:** `https://<TU-SERVICIO>.onrender.com` (endpoint `GET /health` respondiendo `200 Healthy`).
- **Observaciones:** *(Completar con la URL real tras desplegar en Render o cualquier incidencia encontrada).*
