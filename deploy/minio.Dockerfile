FROM golang:1.27.4-bookworm AS server-build
WORKDIR /src
RUN git init && git fetch --depth=1 https://github.com/minio/minio.git 9e49d5e7a648f00e26f2246f4dc28e6b07f8c84a \
    && git checkout --detach FETCH_HEAD
RUN CGO_ENABLED=0 go build -trimpath -o /minio .

FROM debian:bookworm-slim AS base
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates curl \
    && rm -rf /var/lib/apt/lists/*

FROM base AS server
COPY --from=server-build /minio /usr/local/bin/minio
ENTRYPOINT ["minio"]

FROM base AS client
ARG TARGETARCH
RUN case "$TARGETARCH" in \
      amd64) sha=01f866e9c5f9b87c2b09116fa5d7c06695b106242d829a8bb32990c00312e891 ;; \
      arm64) sha=14c8c9616cfce4636add161304353244e8de383b2e2752c0e9dad01d4c27c12c ;; \
      *) exit 1 ;; \
    esac \
    && version=RELEASE.2025-08-13T08-35-41Z \
    && curl -fsSL "https://github.com/minio/mc/releases/download/$version/mc.linux-$TARGETARCH.$version" -o /usr/local/bin/mc \
    && printf '%s  /usr/local/bin/mc\n' "$sha" | sha256sum -c - \
    && chmod 755 /usr/local/bin/mc
