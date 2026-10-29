# Clube do Livro: API (Projeto2)

API de um fórum de clubes do livro: as pessoas criam ou entram em grupos, agendam leituras e discutem cada livro em tópicos.

Este repositório tem só o back-end. A interface (HTML/CSS/JS) está no repositório **Projeto2Front**.

## Tecnologias

- **ASP.NET Core 9** (Web API com controllers)
- **Entity Framework Core 9** + **Pomelo** (MySQL)
- **MySQL 8**
- **JWT** para autenticação e **BCrypt** para as senhas
- **Swagger** (Swashbuckle) para testar a API no navegador

## Pré-requisitos

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [MySQL Server 8](https://dev.mysql.com/downloads/mysql/) rodando em `localhost:3306`
- Ferramenta de migrations do EF Core:
  ```
  dotnet tool install --global dotnet-ef
  ```

## Como rodar

Todos os comandos são executados **dentro da pasta `Projeto2`**.

### 1. Conexão com o MySQL

A conexão está em `appsettings.json`:

```
server=localhost; database=UserData; User=root; Password=12345678
```

Se o seu usuário ou senha do MySQL forem diferentes, **não edite o `appsettings.json`** (ele vai para o git). Guarde a sua versão nos *user secrets*, que ficam só no seu computador:

```
dotnet user-secrets set "ConnectionStrings:AppDbConnectionString" "server=localhost; database=UserData; User=root; Password=SUA_SENHA"
```

O banco `UserData` não precisa existir: o passo 3 cria.

### 2. Segredo do JWT (obrigatório)

O segredo usado para assinar os tokens de login **não fica no repositório**. Cada pessoa gera o seu.

Gere um valor aleatório (PowerShell):

```powershell
$b = New-Object byte[] 48; [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

E salve nos user secrets:

```
dotnet user-secrets set "JWT_SECRET" "COLE_O_VALOR_GERADO_AQUI"
```

Sem esse passo a API **não inicia** e mostra: `JWT_SECRET não configurado`.

> Em um servidor de verdade, use uma variável de ambiente `JWT_SECRET` (user secrets só funcionam em desenvolvimento).

### 3. Criar as tabelas

```
dotnet ef database update
```

### 4. Rodar

```
dotnet run --launch-profile http
```

A API sobe em **http://localhost:5249**. Para parar: `Ctrl + C` no terminal.

## Testando a API

### Swagger

Abra **http://localhost:5249/swagger**.

1. `POST /api/Usuario` para criar uma conta
2. `POST /api/Login/login` e copie o `token` da resposta
3. Clique em **Authorize** 🔒, cole o token (sem a palavra `Bearer`) e confirme

### Arquivo `Projeto2.http`

O arquivo [`Projeto2.http`](Projeto2.http) tem requisições prontas, na ordem: cadastro, login, perfil, grupos, leituras e discussões. O token e os ids passam de uma requisição para a outra automaticamente.

No VS Code, instale a extensão **REST Client** e clique em **Send Request** acima de cada requisição.

## Endpoints

Todas as rotas, exceto cadastro e login, precisam do header `Authorization: Bearer <token>`.

### Conta e usuários

| Método | Rota | O que faz |
|---|---|---|
| POST | `/api/Usuario` | Cadastro |
| POST | `/api/Login/login` | Login (devolve o token) |
| GET | `/api/Login/me` | Usuário logado |
| GET | `/api/Usuario/{id}` | Perfil público |
| GET | `/api/Usuario/{id}/grupos` | Grupos da pessoa (públicos + privados que você também participa) |
| PUT | `/api/Usuario/{id}` | Editar o próprio perfil |
| PUT | `/api/Usuario/{id}/senha` | Trocar a própria senha (pede a atual) |
| DELETE | `/api/Usuario/{id}` | Excluir a própria conta (desativa se tiver mensagens ou grupos) |

### Grupos

| Método | Rota | O que faz |
|---|---|---|
| GET | `/api/Grupo?busca=...` | Explorar grupos |
| GET | `/api/Grupo/meus` | Meus grupos |
| GET | `/api/Grupo/{id}` | Página do grupo |
| POST | `/api/Grupo` | Criar grupo (o criador vira Admin) |
| PUT | `/api/Grupo/{id}` | Editar grupo |
| DELETE | `/api/Grupo/{id}` | Excluir grupo e tudo dele |
| POST | `/api/Grupo/{id}/entrar` · `/sair` | Entrar (grupo público) / sair |
| GET | `/api/Grupo/{id}/membros` | Lista de membros |
| PUT | `/api/Grupo/{id}/membros/{usuarioId}/papel` | Membro ↔ Moderador |
| DELETE | `/api/Grupo/{id}/membros/{usuarioId}` | Remover membro |
| POST | `/api/Grupo/{id}/solicitacoes` | Pedir para entrar (grupo privado) |
| DELETE | `/api/Grupo/{id}/solicitacoes/minha` | Cancelar o meu pedido |
| GET | `/api/Grupo/{id}/solicitacoes` | Pedidos pendentes |
| POST | `/api/Grupo/{id}/solicitacoes/{sid}/aceitar` · `/recusar` | Responder pedido |

### Leituras

| Método | Rota | O que faz |
|---|---|---|
| POST | `/api/Grupo/{id}/leituras` | Agendar leitura (livro + datas) |
| GET | `/api/Grupo/{id}/leituras` | Leituras do grupo |
| GET | `/api/Leitura/minhas` | Leituras em andamento e próximas dos meus grupos |
| GET | `/api/Leitura/{id}` | Uma leitura |
| PUT | `/api/Leitura/{id}` | Mudar as datas |
| DELETE | `/api/Leitura/{id}` | Cancelar a leitura (apaga a discussão) |

### Discussões

| Método | Rota | O que faz |
|---|---|---|
| GET | `/api/Leitura/{id}/topicos` | Tópicos de uma leitura |
| POST | `/api/Leitura/{id}/topicos` | Novo tópico (título + mensagem inicial) |
| GET | `/api/Topico/{id}` | Tópico com as mensagens |
| POST | `/api/Topico/{id}/postagens` | Responder |
| PUT | `/api/Postagem/{id}` | Editar a própria mensagem |
| DELETE | `/api/Postagem/{id}` · `/api/Topico/{id}` | Apagar mensagem / tópico |
| GET | `/api/Atividade?limite=10` | Mensagens recentes nos meus grupos |

## Permissões nos grupos

| Ação | Membro | Moderador | Admin |
|---|:-:|:-:|:-:|
| Ler, criar tópicos e responder | ✅ | ✅ | ✅ |
| Apagar mensagens e tópicos dos outros | | ✅ | ✅ |
| Aceitar ou recusar pedidos de entrada | | ✅ | ✅ |
| Agendar, editar ou cancelar leituras | | | ✅ |
| Editar ou excluir o grupo | | | ✅ |
| Promover moderadores e remover membros | | | ✅ |

Grupos **privados** aparecem no Explorar, mas quem não é membro vê só o nome, a descrição e o número de membros. Para entrar é preciso pedir e ser aceito.

## Estrutura

```
Projeto2/
├── Controllers/    endpoints (BaseController tem o que é comum: usuário logado, papel no grupo)
├── Models/         entidades do banco e DTOs (o que entra e sai da API)
├── Data/           AppDbContext: tabelas, relacionamentos e regras de exclusão
├── Migrations/     histórico do banco (gerado pelo dotnet ef)
├── Program.cs      configuração: banco, JWT, CORS e Swagger
└── Projeto2.http   requisições de teste
```

## Problemas comuns

| Problema | Solução |
|---|---|
| `JWT_SECRET não configurado` ao iniciar | Faça o passo 2 |
| `Access denied for user 'root'` | Usuário/senha do MySQL diferentes: veja o passo 1 |
| `The file is locked by: "Projeto2"` ao compilar | A API ainda está rodando: pare com `Ctrl + C` (ou Shift+F5 no debugger) |
| O front não consegue falar com a API (erro de CORS) | Abra o front pelo Live Server na porta 5500 ou 5501, não com dois cliques no arquivo |
| Swagger não carrega | Não adicione o pacote `Microsoft.AspNetCore.OpenApi`: ele conflita com o Swashbuckle 10 |
