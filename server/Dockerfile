FROM node:24-alpine
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --omit=dev --ignore-scripts --no-audit --no-fund
COPY api.mjs start.mjs preview.mjs ./
USER node
EXPOSE 8081
CMD ["node", "start.mjs"]
