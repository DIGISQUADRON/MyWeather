🇺🇸 [English](README.md) | 🇧🇷 **Português**

# MyWeather (.NET 11 + Minimal API + Blazor)

Aplicação web de portfólio que exibe a projeção da temperatura para **7 dias** a partir de uma cidade, distrito ou ponto de interesse buscado, ou de qualquer ponto clicado em um mapa interativo.

## Preview

![Projeção semanal em São Paulo](docs/images/preview-sao-paulo.jpg)

![Clique no mapa identificando localidade na Argentina](docs/images/preview-terra-do-fogo.jpg)

## Destaques da Arquitetura
- **Zero chaves de API:** utiliza [Open-Meteo](https://open-meteo.com/) para previsão climática e geocoding, [Nominatim (OpenStreetMap)](https://nominatim.openstreetmap.org/) para geocodificação reversa, e **Leaflet + OpenStreetMap** no mapa.
- **Entidades desacopladas:**
  - `MyWeather.Api` isola os modelos internos das APIs externas (`Infrastructure/OpenMeteo` e `Infrastructure/Nominatim`) dos contratos públicos expostos nos endpoints (`Models/`).
  - `MyWeather.Web` possui seus próprios `ViewModels` e consome a Minimal API apenas via HTTP/JSON, sem acoplamento de projeto compartilhado.
- **Internacionalização (`pt-BR` / `en-US`):** seletor de idioma no cabeçalho integrado a `.resx` no Blazor e header `Accept-Language` na Minimal API.
- **Minimal API organizada por recursos:** `CityEndpoints` e `WeatherEndpoints` com validação (`TypedResults.ValidationProblem`), cache em memória (`IMemoryCache`), **Rate Limiting** nativo (`429 Too Many Requests`) e OpenAPI + Scalar.
- **Observabilidade e Resiliência:** OpenTelemetry (tracing distribuído, logs estruturados e métricas customizadas em `WeatherTelemetry`) e **Circuit Breaker + Retry** com `Microsoft.Extensions.Http.Resilience`.

## Estrutura do Repositório

```text
├── MyWeather.slnx
├── docs/images/             # Capturas de tela para documentação
├── src/
│   ├── MyWeather.Api/       # Minimal API (.NET 11) + Open-Meteo / Nominatim + Cache + OpenAPI/Scalar + CORS
│   ├── MyWeather.Web/       # Blazor Web App + Leaflet Map + Gráfico SVG de 7 dias
│   └── MyWeather.Vue/       # Vue 3 + TypeScript + Pinia + Leaflet SPA
└── tests/
    └── MyWeather.Api.Tests/ # Testes unitários com xUnit e HttpMessageHandler mockado
```

## Como Executar

1. Inicie a **Minimal API** (porta `5106`):
   ```bash
   dotnet run --project src/MyWeather.Api
   ```
   - OpenAPI specs (`pt-BR` / `en-US`): `http://localhost:5106/openapi/pt-br.json` e `http://localhost:5106/openapi/en-us.json`
   - Scalar API Reference: `http://localhost:5106/scalar` (seletor de idioma `pt-BR` / `en-US`; execução interativa desabilitada em `Production`)

2. Escolha o frontend (ou rode os dois ao mesmo tempo):
   - **Blazor Web App** (porta `5235`):
     ```bash
     dotnet run --project src/MyWeather.Web
     ```
   - **Vue 3 + Pinia SPA** (porta `5173`):
     ```bash
     cd src/MyWeather.Vue
     npm install
     npm run dev
     ```

3. Execute os **testes**:
   ```bash
   dotnet test
   ```

---

By **Rui De Moraes** • [github.com/ruiapmoraes](https://github.com/ruiapmoraes)
