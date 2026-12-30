import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { startMockWorker } from "@/api";
import { initI18n } from "@/shared/i18n";
import { App } from "./app";
import "./global.css";

const rootElement = document.getElementById("root");

if (rootElement === null) {
  throw new Error("The page has no #root element to render the app into.");
}

if (import.meta.env.DEV) {
  await startMockWorker();
}

await initI18n();

createRoot(rootElement).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
