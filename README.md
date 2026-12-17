# iDefend Console (Admin, Razor Pages)

ASP.NET Core Razor Pages app for agents. It never touches the database. Every call goes
through the iDefend API (`Api:BaseUrl`), signed in as the agent.

The UI design reference is `INVISUS-iDefend-Admin-Design` (React prototype). Screens are
rebuilt here as Razor pages, one at a time.

## Run

1. Open `Invisus.Admin.Web.csproj` in Visual Studio (needs the .NET 10 SDK).
2. `appsettings.json`: `Api:BaseUrl` points at the Dev API (`https://api-dev.idefendhome.com`).
3. Press F5. The site runs at https://localhost:7003. Sign in with an admin account.

## How sign-in works

- The login form posts to the API's `/token` (password grant, client `admin-tools`).
- The API access and refresh tokens stay on the server in `TokenStore` (memory). The browser
  only gets an encrypted cookie holding a random session id.
- `ApiClient` refreshes the token before it expires and retries once on a 401. If the refresh
  fails, the agent is sent back to the login page.
- No tokens, passwords or card data are ever written to the page or to logs.

## Known limits (step 1)

- `TokenStore` is in memory: restarting the app signs everyone out. Move to a shared store
  before running more than one instance.
- The login throttle in the API counts failures per IP. All agents come through this site, so
  the API must be told the real client IP (or exempt this server) before rollout.
- Production needs persistent Data Protection keys so cookies survive restarts.
- Use a dedicated API client (for example `admin-console`) instead of `admin-tools`.

## Pages

- `/Login`, `/Logout`
- `/Customers` search (fields supported by `GET v1/admin/customers`)
- `/Customers/Detail?id=` summary, notes (add), transactions (monthly, purchases, failed)
