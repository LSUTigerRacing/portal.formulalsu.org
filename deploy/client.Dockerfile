# Built from the repository root by send.sh, because the client's packages are locked in the root bun.lock.
# Everything but the last stage runs on your computer's own processor type ($BUILDPLATFORM): the output works on any.
FROM --platform=$BUILDPLATFORM oven/bun:1.4.5-slim AS base
WORKDIR /app
# Packages first, so changing code doesn't download them again. Bun needs every workspace's package.json.
COPY package.json bun.lock bunfig.toml ./
COPY client/package.json client/
COPY common/package.json common/
COPY database/package.json database/

FROM base AS build
RUN bun ci --filter . --filter ./common --filter ./client
COPY tsconfig*.json ./
COPY common/ common/
COPY client/ client/
RUN cd client && bun run build

# The build leaves the packages in "dependencies" out of its bundle, so they're installed here without the build tools.
FROM base AS packages
RUN bun ci --production --filter ./client

FROM oven/bun:1.4.5-slim
COPY --from=packages /app /app
COPY --from=build /app/client/build /app/client/build
WORKDIR /app/client
USER bun
CMD ["bun", "run", "./build/index.js"]
