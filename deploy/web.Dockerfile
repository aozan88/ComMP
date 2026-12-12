# ComMP web admin panel for ONE product, served by Caddy (HTTPS) which also proxies /api
# to that product's API. API_URL is the product's public origin (same host as the web app).
#   docker build -f deploy/web.Dockerfile --build-arg PRODUCT=af --build-arg API_URL=https://af.example -t commp-web-af .
FROM node:24-alpine AS build
ARG PRODUCT
ARG API_URL
RUN test "$PRODUCT" = af -o "$PRODUCT" = budox || (echo "PRODUCT must be af or budox" && exit 1)
RUN case "$API_URL" in https://*) ;; *) echo "API_URL must be an https:// origin" && exit 1;; esac
RUN corepack enable
WORKDIR /src
COPY . .
RUN pnpm install --frozen-lockfile --filter web...
# Values in the environment win over apps/web/.env.<product>.
ENV VITE_API_URL=${API_URL}
RUN pnpm --filter web exec tsc -b && pnpm --filter web exec vite build --mode ${PRODUCT} --outDir /out

FROM caddy:2-alpine
COPY --from=build /out /srv
COPY deploy/Caddyfile /etc/caddy/Caddyfile
