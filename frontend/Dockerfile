FROM node:26-alpine AS deps
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .

FROM deps AS test
ENTRYPOINT ["npx", "ng", "test", "--watch=false"]

FROM deps AS build
RUN npx ng build

FROM nginx:stable-alpine
# La imagen sustituye las variables de entorno de la plantilla al arrancar
COPY nginx.conf /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist/gestion-turnos/browser /usr/share/nginx/html
