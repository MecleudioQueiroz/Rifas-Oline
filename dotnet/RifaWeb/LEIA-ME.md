# Rifa (Casamento Richardson e Tainã) — versão ASP.NET Core

Mesmo site, mesmo visual, mesmo funcionamento da versão em PHP (pasta raiz do
repositório). Só o motor por baixo mudou de PHP para **ASP.NET Core (.NET 10)**.
A versão em PHP continua intacta e funcionando — esta é uma cópia separada,
para você testar e decidir quando (ou se) trocar de vez.

## O que é igual à versão PHP
- As páginas `index.html` (comprador) e `vendedor.html` (vendedor), o `app.js`,
  o `style.css`, o `sw.js` e os ícones são os mesmos arquivos, sem mudança visual.
- Login do vendedor por senha, sessão de 30 dias, geração da imagem para o
  Status do WhatsApp, abrir/baixar Excel: tudo funciona do mesmo jeito.
- Quantidade de números e valor continuam configuráveis (200 números, R$ 10,00).

## O que mudou por baixo
- A "API" não é mais `api.php?a=...`; agora são rotas limpas: `/api/list`,
  `/api/login`, `/api/logout`, `/api/set`, `/api/unset`, `/api/import`.
- A senha do vendedor fica em `senha.json` (antes era `config.php`).
- A quantidade e o valor ficam em `appsettings.json`, dentro de `"Rifa"`
  (antes era `settings.php`).
- As vendas ficam em `Data/rifa.json` (antes era `data/rifa.json`).
- **Não precisa mais de `.htaccess`**: a pasta `Data/` fica fora da pasta
  pública (`wwwroot/`), então ninguém consegue acessá-la pelo navegador,
  nem por engano. Isso é mais simples e mais seguro que a versão PHP.

## Antes de publicar: defina a senha
1. Copie `senha.exemplo.json` para `senha.json` (mesma pasta do `.csproj`).
2. Abra `senha.json` e troque `"TROCAR-ESTA-SENHA"` pela senha real do vendedor.
3. `senha.json` não entra no Git (está no `.gitignore`), igual o `config.php` antes.

## Testar no seu computador (Windows, com o SDK do .NET instalado)
1. Instale o **.NET SDK 10** (ou a versão LTS mais recente): https://dotnet.microsoft.com/download
2. Abra um terminal nesta pasta (`dotnet/RifaWeb`) e rode:
   ```
   dotnet run
   ```
3. Acesse `http://localhost:5000` (comprador) e `http://localhost:5000/vendedor.html` (vendedor).
   O terminal mostra o endereço exato ao iniciar.

Isso serve ao mesmo propósito que o XAMPP servia para a versão PHP: testar
localmente antes de publicar, ou usar como solução temporária se a hospedagem
cair.

## Publicar de verdade: onde isso roda
**Importante:** ASP.NET Core **não roda em hospedagem compartilhada comum de
PHP/cPanel**, como os planos básicos da HostGator. Para publicar esta versão,
você precisa de um dos seguintes:
- Um **VPS** (Linux ou Windows) onde você instala o .NET e roda o site você mesmo.
- Um serviço que já entende .NET, como **Azure App Service**, Railway, Render
  ou outro provedor de nuvem.
- Se a HostGator tiver algum plano específico para .NET/Windows, pergunte ao
  suporte deles se ele atende — a maioria dos planos deles é só PHP/Linux.

### Publicar os arquivos (em qualquer um desses casos)
Dentro da pasta `dotnet/RifaWeb`, rode:
```
dotnet publish -c Release -o publicar
```
Isso gera a pasta `publicar/` com tudo pronto. Copie essa pasta inteira para o
servidor, mais o `senha.json` com a senha real (ele não vai junto no publish
se você não criá-lo antes — confira se está na pasta `publicar/` depois).

### Rodando num VPS Linux (exemplo)
1. Instale o **ASP.NET Core Runtime** (não precisa do SDK completo) no servidor.
2. Rode: `dotnet RifaWeb.dll --urls http://0.0.0.0:5000`
3. Para ficar no ar sozinho e reiniciar se cair, crie um serviço do systemd
   que rode esse comando, e um **nginx** na frente redirecionando a porta 80/443
   para a 5000 (isso também resolve o HTTPS, com Certbot/Let's Encrypt).
4. Se precisar, eu ajudo a escrever o arquivo do serviço e a configuração do nginx
   quando você tiver o VPS em mãos.

### Rodando num servidor Windows com IIS
1. Instale o **.NET Hosting Bundle** no servidor (inclui o módulo do IIS para ASP.NET Core).
2. Crie um site no IIS apontando para a pasta `publicar/`.
3. O IIS cuida de iniciar/reiniciar o processo sozinho.

## Se quiser rodar sem instalar nada no servidor (self-contained)
```
dotnet publish -c Release -r linux-x64 --self-contained true -o publicar
```
(troque `linux-x64` por `win-x64` para Windows). Gera um pacote que já leva o
.NET dentro, útil em VPS baratos onde você não quer instalar o runtime à parte.

## Quando migrar de vez
Enquanto você testa, as vendas da versão PHP (na HostGator) e as desta versão
ficam em arquivos separados — **não se misturam sozinhas**. Quando decidir
trocar de vez:
1. Pare de vender pela versão PHP.
2. Baixe o Excel da versão PHP (botão **Baixar Excel** no painel do vendedor).
3. Na versão ASP.NET Core já publicada, use **Abrir Excel** com esse arquivo
   para trazer as vendas existentes.
4. Só então divulgue o link novo para os compradores.
