# Contexto de build: la carpeta frontend/ (ver docker-compose.yml).
FROM node:22-alpine AS build
WORKDIR /app

# Primero las dependencias: la instalación queda en caché mientras package*.json no cambie.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npx ng build --configuration production

FROM nginx:alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/frontend/browser /usr/share/nginx/html
EXPOSE 80
