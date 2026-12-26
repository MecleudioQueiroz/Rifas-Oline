# Rifa Solidária – instalação na HostGator

Dois endereços, mesma rifa:

- **Comprador:** `https://SEUSITE.com.br/rifa/` → só escolhe os números e envia pelo WhatsApp.
- **Vendedor:** `https://SEUSITE.com.br/rifa/vendedor.html` → pede senha; marca vendas, informa nomes, abre/baixa Excel.

## Passos (cPanel da HostGator)

1. Abra `config.php` e troque `TROCAR-ESTA-SENHA` pela senha do vendedor (o sistema não deixa entrar com a senha padrão).
2. No cPanel, abra **Gerenciador de Arquivos** → `public_html` → crie a pasta `rifa`.
3. Envie para dentro dela **todos** os arquivos deste projeto, mantendo a pasta `data/`:
   `index.html, vendedor.html, app.js, style.css, api.php, config.php, .htaccess, data/.htaccess`
   (mostre arquivos ocultos no Gerenciador para enxergar os `.htaccess`).
4. Dê permissão de escrita (755 ou 775) à pasta `data/`. O arquivo `data/rifa.json` é criado sozinho na primeira venda.
5. Abra os dois endereços e teste: entre no vendedor, marque um número, abra o link do comprador e veja o número como vendido. Depois desmarque.

## Observações
- Os nomes dos participantes **não** são enviados ao comprador, só quais números estão vendidos.
- Para backup, baixe `data/rifa.json` ou use **Baixar Excel** no painel do vendedor.
- Precisa de PHP 7.4+ (a HostGator já oferece).

## Instalar como aplicativo (celular)
- **Android (Chrome):** na página, toque em **📲 Instalar no celular** e confirme.
- **iPhone (Safari):** toque em **Compartilhar** → **Adicionar à Tela de Início**.
- O vendedor instala pelo endereço `/vendedor.html` e ganha um ícone separado ("Rifa Vendedor"). O login dele dura 30 dias.
- Exige **HTTPS** no endereço (certificado do cPanel/AutoSSL). Sem HTTPS o navegador não oferece a instalação.
- Ao atualizar os arquivos no servidor, o app instalado pega a versão nova na próxima abertura com internet.

## Imagem para o status do WhatsApp
No painel do vendedor, toque em **📸 Imagem para o Status**. A página gera uma imagem 9:16 no mesmo visual da rifa, com a quantidade de vendidos e livres e a grade de 1 a 200 (vendidos riscados em azul, livres em branco). Use **Compartilhar** (celular) ou **Baixar imagem**. Os nomes dos participantes não aparecem na imagem.

## Quantidade e valor dos números
Ficam em `settings.php` (`total` e `valor`). Atualmente: 200 números de R$ 10,00. O `config.php` guarda só a senha do vendedor.

## Se a HostGator cair: publicar temporariamente no XAMPP

### 1. Colocar o site no XAMPP
1. Instale o XAMPP (se ainda não tiver): apachefriends.org.
2. Copie a pasta inteira do projeto para dentro de `C:\xampp\htdocs\rifa` (crie a pasta `rifa`).
3. No `config.php` dentro dessa pasta, confira se já está com a senha do vendedor (não a padrão).
4. Abra o **XAMPP Control Panel** e clique **Start** ao lado de **Apache**.
5. Teste no navegador: `http://localhost/rifa/` (comprador) e `http://localhost/rifa/vendedor.html` (vendedor).

### 2. Se o Apache não iniciar (porta 80 ocupada)
Geralmente é Skype, IIS ou o "World Wide Web Publishing Service" do Windows usando a porta 80.
- Mais simples: feche o programa que está usando a porta.
- Ou mude a porta do Apache: no Control Panel, botão **Config** → **Apache (httpd.conf)**, troque `Listen 80` por `Listen 8080` e `ServerName localhost:80` por `ServerName localhost:8080`, salve e reinicie o Apache. O site passa a abrir em `http://localhost:8080/rifa/`.

### 3. Confira a segurança antes de divulgar
Tente abrir `http://localhost/rifa/config.php` e `http://localhost/rifa/data/rifa.json` no navegador.
- **Certo:** dá erro 403 (acesso negado).
- **Errado:** se abrir e mostrar texto, o `.htaccess` não está ativo. No XAMPP isso é raro (vem habilitado por padrão), mas se acontecer, não divulgue o link até resolver — senão a senha do vendedor e as vendas ficam expostas.

### 4. Deixar acessível para o vendedor e os compradores
O XAMPP sozinho só responde no seu computador (`localhost`). Para outras pessoas acessarem, duas opções:

**Opção recomendada: túnel (ex.: ngrok)** — rápido, já vem com HTTPS, não mexe no roteador.
1. Baixe o ngrok (ngrok.com), crie uma conta gratuita e siga a configuração inicial do site.
2. Rode `ngrok http 80` (ou a porta que o Apache estiver usando).
3. Ele dá um endereço público tipo `https://xxxx.ngrok-free.app` — é esse link que você compartilha.
4. Atenção: o endereço muda toda vez que você reinicia o ngrok, então precisa reenviar o link. Seu computador e o ngrok precisam ficar ligados o tempo todo.

**Opção alternativa: redirecionar a porta no roteador** — fica com endereço mais estável, mas dá mais trabalho e não tem HTTPS pronto.
1. Descubra o IP local do computador (`ipconfig`, procure "Endereço IPv4", ex.: `192.168.0.15`).
2. Entre no roteador (geralmente `192.168.0.1` ou `192.168.1.1`) e procure **Port Forwarding / Redirecionamento de portas**.
3. Redirecione a porta 80 (externa) para esse IP local na porta 80 (ou a porta que o Apache usa).
4. Descubra seu IP público (pesquise "meu ip" no Google) — esse é o endereço para compartilhar. Se ele mudar com frequência, use um serviço gratuito de DNS dinâmico (No-IP, DuckDNS) para ter um endereço fixo.
5. Sem HTTPS, o botão de instalar como app não funciona e a senha do vendedor trafega sem criptografia — use só como solução de emergência.

### 5. Importante: não deixar os dois rodando ao mesmo tempo
Enquanto o XAMPP estiver no ar, use **só ele** para marcar vendas. Quando a HostGator voltar:
1. No painel do vendedor (ainda no XAMPP), clique **Baixar Excel** para ter as vendas feitas nesse meio tempo.
2. Volte a usar o link da HostGator.
3. No painel do vendedor da HostGator, use **Abrir Excel** com esse arquivo para não perder as vendas feitas no XAMPP (confira se não falta nenhuma venda que já estava na HostGator antes dela cair).
4. Pare o XAMPP (ou pelo menos pare de divulgar o link dele).
