FROM node:22-alpine AS build
WORKDIR /source
COPY frontend/pantrypal-web/package*.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/pantrypal-web/ ./
RUN npm run build

FROM nginx:alpine
COPY infrastructure/docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /source/dist/pantrypal-web/browser /usr/share/nginx/html
