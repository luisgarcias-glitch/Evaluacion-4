# Catálogo Galáctico API (Seguridad, JWT, Serilog, Docker y Render)

Web API en **ASP.NET Core 10**, **EF Core + MySQL**, **JWT con roles**, **BCrypt**, **cifrado AES-256-GCM**, **Serilog** y **Docker** adaptada con la arquitectura de seguridad de `BackofficeApi`.

## Ejecución local

1. Configurar secretos con Secret Manager:
```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=catalogo_galactico;User=catalogo_user;Password=TU_CLAVE;"
dotnet user-secrets set "Jwt:Clave" "$(openssl rand -base64 32)"
dotnet user-secrets set "Cifrado:Clave" "$(openssl rand -base64 32)"
dotnet user-secrets set "Admin:Email" "admin@catalogo.local"
dotnet user-secrets set "Admin:Password" "CambiaEstaClave123"
```

2. Generar migración (si aún no existe) y ejecutar:
```bash
dotnet restore
dotnet ef migrations add SeguridadJwtOwnership
dotnet run
```

Swagger disponible en `http://localhost:5100/swagger` y archivo de pruebas en `CatalogoGalactico.http`.

## Ejecución con Docker Compose

```bash
cp .env.example .env
# Completa las claves generadas con openssl rand -hex 16 y openssl rand -base64 32
docker compose up -d --build
```

La API queda disponible en `http://localhost:8080` con healthcheck en `GET /health`.
