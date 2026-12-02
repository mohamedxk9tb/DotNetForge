# Assets — Diagrams

Hand-drawn SVG diagrams for the hard ideas in DotNetForge. Each diagram is a simple picture with boxes and arrows. Open any `.svg` file in your browser to see it.

## Diagram List

| File | What it shows | Used in |
|---|---|---|
| `request-lifecycle.svg` | How one HTTP request travels through an ASP.NET Core app | Level 2, note 02 — Routing and Middleware |
| `middleware-pipeline.svg` | The middleware pipeline, in order | Level 2, note 02 — Routing and Middleware |
| `di-lifetimes.svg` | Transient vs Scoped vs Singleton lifetimes | Level 2, note 03 — Dependency Injection |
| `ef-core-n-plus-1.svg` | The N+1 query problem: bad vs good | Level 3, note 04 — Good Queries and the N+1 Problem |
| `jwt-flow.svg` | Login, token, and protected request | Level 4, note 01 — JWT Auth |
| `clean-architecture.svg` | Clean Architecture layers and the dependency rule | Level 5, note 01 — Clean Architecture |
| `caching-flow.svg` | Cache hit, cache miss, and invalidation on write | Level 4, note 03 — Caching with Redis |
| `cqrs-flow.svg` | CQRS Lite: commands and queries on separate paths, one shared store | Level 5, note 02 — CQRS |
| `docker-deploy.svg` | From code to Docker image to running containers | Level 5, note 04 — Docker and Deployment |
| `testing-pyramid.svg` | Unit, integration, and end-to-end tests | Level 5, note 03 — Testing with xUnit |
| `refresh-token-rotation.svg` | Refresh token rotation: the old token dies and the new one lives 7 days | Level 6, note 06 — Refresh Token Rotation |
| `outbox-flow.svg` | The outbox pattern: order and message in one transaction, publisher, queue, idempotent consumer | Level 6, note 03 — Messaging: RabbitMQ and the Outbox |

## Animated Diagrams

The `animated/` folder holds 6 animated versions (SMIL animation, no JavaScript) of the hardest flows. Open any `.svg` file in your browser to see the motion.

| File | What it shows | Used in |
|---|---|---|
| `animated/middleware-pipeline.svg` | A request travels through the middleware pipeline | Level 2, note 02 — Routing and Middleware |
| `animated/jwt-flow.svg` | Login, token, and protected request, step by step | Level 4, note 01 — JWT Auth |
| `animated/n-plus-1.svg` | Bad: 1 + N queries vs good: 1 query with `Include` | Level 3, note 04 — Good Queries and the N+1 Problem |
| `animated/di-lifetimes.svg` | Singleton vs Scoped vs Transient, side by side | Level 2, note 03 — Dependency Injection |
| `animated/caching-flow.svg` | Cache hit (fast) vs cache miss (slow) | Level 4, note 03 — Caching with Redis |
| `animated/cqrs-flow.svg` | Commands and queries on separate paths, one shared store | Level 5, note 02 — CQRS |

## Icons

The `icons/` folder holds 7 simple flat icons, one per level plus one for tools: `level-1.svg` to `level-6.svg` and `tools.svg`. The Level 1, Level 2, and Level 6 icons are shown at the top of their level READMEs.

## Color Palette

| Color | Hex | Used for |
| --- | --- | --- |
| Navy | `#1a1a2e` | Main text, titles, and primary boxes and fills |
| Red | `#b91c1c` | Arrows, highlights, and warnings — use sparingly |
| Gray | `#6b7280` | Secondary text, captions, and muted details |
| Dark gray | `#555555` | Secondary text in some diagrams |
| Light gray | `#f5f5f5` | Light box fills |
| Light red | `#fde8e8` | Light warning fills |
| Light green | `#e8f5e9` | Light success fills |

All diagrams and icons use these colors plus white (`#ffffff`). The palette is navy, red, and gray as the main three, with the four light/dark shades above for fills and secondary text.

## Banner

**The banner image (`banner.png`) will be added later by Mohamed.**

Do not create a placeholder banner. Do not generate a banner image. When the banner is ready, it goes in this folder as `banner.png` and is used as the repo header image.

## How To Edit a Diagram

1. Open the `.svg` file in any text editor. It is plain XML.
2. Change the text inside `<text>` elements. Keep labels short.
3. Save, then open the file in a browser to check it.
4. Keep the style: dark text (`#1a1a2e`) on white or light boxes, red (`#b91c1c`) only for arrows and highlights.
