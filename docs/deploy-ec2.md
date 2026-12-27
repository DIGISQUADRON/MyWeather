# Deploy Automático na EC2 via GitHub Actions

O workflow em [ci-cd.yml](../.github/workflows/ci-cd.yml) executa:
1. **CI (`ci`):** roda em `ubuntu-latest` (`dotnet restore`, `dotnet build`, `dotnet test`, build do `MyWeather.Vue`, `dotnet publish` `linux-x64` self-contained).
2. **CD (`deploy`):** roda direto no **Self-hosted Runner** da EC2 em `push` para `main`/`master` (ou disparo manual), extrai os pacotes para `/opt/myweather-api` (`127.0.0.1:5000`) e `/opt/myweather-web` (`127.0.0.1:5001`), reinicia `myweather-api.service` e `myweather-web.service` no `systemd` e valida `http://127.0.0.1:5000/health` e `http://127.0.0.1:5001/`.

---

## 1. Secrets opcionais no GitHub

Com o **Self-hosted Runner** instalado na EC2, não são necessários secrets de SSH (`EC2_HOST`, `EC2_USER`, `EC2_SSH_KEY`). Os únicos secrets opcionais (caso queira sobrescrever os padrões) são:

| Secret | Valor padrão |
| :--- | :--- |
| `API_REMOTE_DIR` | `/opt/myweather-api` |
| `WEB_REMOTE_DIR` | `/opt/myweather-web` |
| `API_SERVICE` | `myweather-api.service` |
| `WEB_SERVICE` | `myweather-web.service` |

---

## 2. Configuração única na instância EC2

Crie os diretórios com permissão para o seu usuário (substitua `ubuntu` pelo seu `EC2_USER`):

```bash
sudo mkdir -p /opt/myweather-api /opt/myweather-web
sudo chown -R ubuntu:ubuntu /opt/myweather-api /opt/myweather-web
```

### Serviço `myweather-api.service`
Crie `/etc/systemd/system/myweather-api.service`:

```ini
[Unit]
Description=MyWeather Minimal API (.NET 11)
After=network.target

[Service]
WorkingDirectory=/opt/myweather-api
ExecStart=/opt/myweather-api/MyWeather.Api
Restart=always
RestartSec=5
User=ubuntu
Environment=ASPNETCORE_ENVIRONMENT=Production

[Install]
WantedBy=multi-user.target
```

### Serviço `myweather-web.service`
Crie `/etc/systemd/system/myweather-web.service`:

```ini
[Unit]
Description=MyWeather Blazor Web App (.NET 11)
After=network.target myweather-api.service

[Service]
WorkingDirectory=/opt/myweather-web
ExecStart=/opt/myweather-web/MyWeather.Web
Restart=always
RestartSec=5
User=ubuntu
Environment=ASPNETCORE_ENVIRONMENT=Production

[Install]
WantedBy=multi-user.target
```

Habilite os serviços e libere o `sudo systemctl restart` sem senha apenas para esses 2 serviços:

```bash
sudo systemctl daemon-reload
sudo systemctl enable myweather-api.service myweather-web.service

echo "ubuntu ALL=(ALL) NOPASSWD: /bin/systemctl restart myweather-api.service, /bin/systemctl restart myweather-web.service, /bin/systemctl is-active --quiet myweather-api.service, /bin/systemctl is-active --quiet myweather-web.service" | sudo tee /etc/sudoers.d/myweather-deploy
sudo chmod 440 /etc/sudoers.d/myweather-deploy
```
