# ── Stage 1: build ────────────────────────────────────────────────────────────
# Node.js image runs npm install and vite build.
# The output is a dist/ folder of plain HTML, CSS, and JS — no Node at runtime.
FROM node:22-alpine AS build

WORKDIR /app

# Copy package files and install dependencies first.
# Same layer-caching trick as the backend: a code-only change won't
# re-download npm packages — only a package.json change will.
COPY package.json package-lock.json ./
RUN npm ci

# Copy the rest of the source and build for production.
COPY . .
RUN npm run build

# ── Stage 2: runtime ──────────────────────────────────────────────────────────
# nginx serves the static files. No Node.js, no Vite — just a web server.
FROM nginx:alpine AS runtime

# Replace the default nginx config with ours.
# Our config adds the /api proxy and the SPA fallback.
COPY nginx.conf /etc/nginx/conf.d/default.conf

# Copy the built React app from stage 1 into nginx's default serve directory.
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
