/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_COMMP_PRODUCT: string;
  readonly VITE_API_URL: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
