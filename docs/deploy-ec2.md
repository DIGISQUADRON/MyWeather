# Deploy Automático na EC2 via GitHub Actions

O workflow em [ci-cd.yml](../.github/workflows/ci-cd.yml) executa:
1. **CI (`ci`):** `dotnet restore`, `dotnet build`, `dotnet test` (unitários e integração), build do `MyWeather.Vue`, `dotnet publish` (`linux-x64` self-contained) e validação dos binários gerados.
2. **CD (`deploy`):** apenas em `push` para `main` (ou disparo manual), envia os `.tar.gz` para a EC2, atualiza `/opt/myweather-api` e `/opt/myweather-web`, reinicia `myweather-api.service` e `myweather-web.service` no `systemd` e valida `http://127.0.0.1:5106/health`.

---

## 1. Secrets no GitHub

Em **Settings $\rightarrow$ Secrets and variables $\rightarrow$ Actions**, cadastre:

| Secret | Exemplo / Descrição |
| :--- | :--- |
| `EC2_HOST` | IP público ou domínio da instância EC2 |
| `EC2_USER` | Usuário SSH (ex.: `ubuntu` ou `ec2-user`) |
| `EC2_SSH_KEY` | Conteúdo completo da sua chave privada `.pem` |
| `EC2_PORT` *(opcional)* | Porta SSH (padrão `22`) |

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
