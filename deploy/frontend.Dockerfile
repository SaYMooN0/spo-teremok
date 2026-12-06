FROM node:26.13.1-bookworm-slim AS build
WORKDIR /app
COPY frontend/package*.json ./
RUN npm ci --ignore-scripts
COPY frontend/ ./
RUN npm run build && npm prune --omit=dev --ignore-scripts

FROM node:26.13.1-bookworm-slim
WORKDIR /app
ENV NODE_ENV=production
COPY --from=build --chown=node:node /app/package.json ./
COPY --from=build --chown=node:node /app/node_modules/ ./node_modules/
COPY --from=build --chown=node:node /app/build/ ./build/
USER node
CMD ["node", "build"]
