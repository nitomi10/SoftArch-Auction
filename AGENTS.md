<!--VITE PLUS START-->

# Using Vite+, the Unified Toolchain for the Web

This project is using Vite+, a unified toolchain built on top of Vite, Rolldown, Vitest, tsdown, Oxlint, Oxfmt, and Vite Task. Vite+ wraps runtime management, package management, and frontend tooling in a single global CLI called `vp`. Vite+ is distinct from Vite, and it invokes Vite through `vp dev` and `vp build`. Run `vp help` to print a list of commands and `vp <command> --help` for information about a specific command.

Docs are local at `node_modules/vite-plus/docs` or online at https://viteplus.dev/guide/.

## Built-in Commands vs Scripts

`vp <name>` runs a built-in command. `vp run <name>` runs a `package.json` script or a `vite.config.ts` task. Scripts cannot overwrite built-ins, so `vp dev` and `vp run dev` may do different things. Check `package.json` and `vite.config.ts` first, and run `vp run <name>` when the project defines a script or task with that name.

## Running Scripts

Run TypeScript and JavaScript files with `vpx <file>`, for example `vpx ./scripts/seed.ts --dry-run`. It handles enums, decorators, JSX, and tsconfig `paths`, so do not add `tsx` or `ts-node` to run scripts. `vpx --watch <file>` reruns the file when a file it uses changes, in place of `tsx watch`. `vp node <file>` runs plain Node.js.

## Tool Versions

Run `vp toolchain` to show versions and relationships in the active Vite+
release. Add a tool name to select part of the graph. For example, run
`vp toolchain vite`. Use `--global` to ignore the local `vite-plus` package. Use
`vp why <package>` to show the package-manager dependency graph.

## Review Checklist

- [ ] Run `vp install` after pulling remote changes and before getting started.
- [ ] Run `vp check` and `vp test` to format, lint, type check and test changes.
- [ ] Check if there are `vite.config.ts` tasks or `package.json` scripts necessary for validation, run via `vp run <script>`.
- [ ] If setup, runtime, or package-manager behavior looks wrong, run `vp env doctor` and include its output when asking for help.

<!--VITE PLUS END-->

# Backend

- The .NET backend is a three-project ASP.NET Core 10 solution:
  - `backend/src/AuctionHouse.Api`: controllers, API DTOs, mapping, middleware, and composition root.
  - `backend/src/AuctionHouse.Business`: domain entities, rules, service/repository interfaces, and service implementations.
  - `backend/src/AuctionHouse.Data`: EF Core, PostgreSQL/Identity configuration, migrations, repositories, object storage, SSE, and external services.
- Preserve dependency direction: API -> Business + Data, and Data -> Business. Controllers use business service interfaces and map domain entities to API DTOs; data access implementations live in Data.
- Keep money as whole-HUF `decimal` values. A bid reserves `bidAmount + ceil(bidAmount * 0.05)`: the bidder loses available balance and gains hold, then the previous leader's hold is released.
- Keep auction lifecycle and ownership rules in business services. Status is derived as cancelled, closed, upcoming, or active; only upcoming auctions can be edited/deleted, only active auctions can be cancelled/closed/bid on, and expired auctions are settled by the worker.
- Account deletion and auction/bid financial changes must remain transactional. Preserve bid history and auction records after user deletion with nullable user references; do not bypass the service rules in controllers.
- Add EF Core schema changes through migrations in `AuctionHouse.Data/Migrations` and update the matching entity configuration rather than changing the model snapshot manually.
- Preserve API contracts: route prefix `/api`, 64-bit IDs, ISO 8601 UTC strings, camelCase JSON, bare arrays, and RFC 9457 problem details via `ExceptionHandlingMiddleware`. Use existing domain exceptions for expected 404/409/403/422 outcomes.
- Authentication uses ASP.NET Core Identity and the `auctionhouse.auth` cookie. Respect `[Authorize]`/`[AllowAnonymous]` on controllers and never expose bid buyer identity in API history.
- Configuration is environment-based (`ConnectionStrings__AuctionHouse`, `AWS__...`, `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`, `Cookie__SameSite`, `Cors__AllowedOrigins__0`, `UseMockServices`, and `AI_API_KEY`/`Ai__...`). Keep secrets in `.env`; never commit them.
- `UseMockServices=true` uses in-memory Identity and mock business services and requires neither PostgreSQL nor Garage. Use it for normal API tests and local mock development.
- Mirror shared limits and validation in both frontend and backend. Key backend limits are title 120 chars, description 5000 chars, 5 tags, tag length 30 chars, PNG maximum 5 MiB, password minimum 12 chars, and whole positive HUF transfers.
- Run `dotnet test backend/AuctionHouse.slnx` for the complete backend suite. Use the focused project/test class while iterating.

# Documentation

- Keep [documentation.md](docs/documentation.md) concise and descriptive. Document architecture and behavior, not implementation trivia or source-file inventories.
- Keep the documentation synchronized with [specification.md](docs/specification.md). Specification changes must be reflected in the relevant product, domain, UI, or architecture sections.
- Keep the documentation synchronized with [deployment-guide.md](docs/deployment-guide.md). Treat it as the deployment source of truth and mirror its requirements and commands in the deployment sections of `docs/documentation.md`.
- Do not add concrete source-file paths or names to documentation files under `docs/`, except in its deployment guide section. Prefer component, module, protocol, and behavior names.
