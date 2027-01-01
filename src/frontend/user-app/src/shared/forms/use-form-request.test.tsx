import { expect, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { ApiHttpError } from "@/api";
import type { ApiFieldError, ProblemCode } from "@/api";
import { I18nProvider, setLanguage, useTranslation } from "@/shared/i18n";
import { useFormRequest } from "./use-form-request";

/**
 * The texts of a page no feature has: a form that saves a recipe.
 */
const recipeTexts = {
  en: { saving: "Saving the recipe…", saved: "The recipe is saved.", tooOften: "Wait before you save it again." },
  es: { saving: "Guardando la receta…", saved: "La receta está guardada.", tooOften: "Espera antes de guardarla." },
} as const;

const recipeFields = ["dish", "servings"] as const;

const traceId = "00-shared-forms-trace-07";

const serverTexts = { title: "The recipe service failed.", detail: "RecipeStore threw at line 12." };

const refusal = (code: ProblemCode, errors: ApiFieldError[] = []): ApiHttpError =>
  new ApiHttpError(400, { ...serverTexts, status: 400, traceId, code, errors });

const useRecipeRequest = () => {
  const texts = recipeTexts[useTranslation().language];

  return useFormRequest({
    fields: recipeFields,
    problemText: (code) => (code === "RateLimited" ? texts.tooOften : undefined),
    progressText: texts.saving,
    successText: (key: "saved") => texts[key],
  });
};

/**
 * Runs the hook for the recipe form.
 *
 * @returns The holder of what the hook gives at the last render.
 */
const renderRequest = async () => {
  const { result } = await renderHook(useRecipeRequest, { wrapper: I18nProvider });
  return result;
};

test("shows the text of the page for a problem code it names", async () => {
  const request = await renderRequest();

  const outcome = await request.current.send(() => Promise.reject(refusal("RateLimited")));

  expect(outcome).toEqual({ kind: "problem", code: "RateLimited" });
  await expect
    .poll(() => request.current.message)
    .toEqual({ problem: { text: recipeTexts.en.tooOften, alertKey: 1, traceIdLine: undefined } });
});

test("shows the common text with the trace id line for a code it does not name", async () => {
  const request = await renderRequest();

  const outcome = await request.current.send(() => Promise.reject(refusal("NotSignedIn")));

  expect(outcome).toEqual({ kind: "problem", code: "NotSignedIn" });
  await expect
    .poll(() => request.current.message)
    .toEqual({
      problem: {
        text: "The server failed to answer. Try again.",
        alertKey: 1,
        traceIdLine: `Trace ID: ${traceId}`,
      },
    });
});

test("gives the field errors of a refused request in its outcome", async () => {
  const request = await renderRequest();
  const errors: ApiFieldError[] = [
    { field: "servings", code: "Invalid" },
    { field: "dish", code: "TooLong", limit: 80 },
    { field: "dish", code: "Required" },
  ];

  const outcome = await request.current.send(() => Promise.reject(refusal("ValidationFailed", errors)));

  expect(outcome).toEqual({
    kind: "fieldErrors",
    errors: { servings: { code: "Invalid" }, dish: { code: "TooLong", limit: 80 } },
    traceId,
  });
  await expect.poll(() => request.current.isSending).toBe(false);
  expect(request.current.message).toEqual({});
});

test("changes a shown message with the language", async () => {
  const request = await renderRequest();
  await request.current.send(() => Promise.reject(refusal("RateLimited")));
  await expect.poll(() => request.current.message.problem?.text).toBe(recipeTexts.en.tooOften);

  await setLanguage("es");

  await expect.poll(() => request.current.message.problem?.text).toBe(recipeTexts.es.tooOften);

  await request.current.send(() => Promise.resolve(), "saved");
  await expect.poll(() => request.current.message.status?.text).toBe(recipeTexts.es.saved);

  await setLanguage("en");

  await expect.poll(() => request.current.message.status?.text).toBe(recipeTexts.en.saved);
});

test("keeps the progress text until the answer is there", async () => {
  const request = await renderRequest();
  const answers: ((text: string) => void)[] = [];
  const held = new Promise<string>((resolve) => {
    answers.push(resolve);
  });

  const sent = request.current.send(() => held, "saved");
  await expect
    .poll(() => request.current.message)
    .toEqual({ status: { tone: "progress", text: recipeTexts.en.saving } });
  request.current.clear();
  const second = await request.current.send(() => Promise.resolve("a second request"));

  expect(second).toBeUndefined();
  expect(request.current.isSending).toBe(true);
  expect(request.current.message.status?.text).toBe(recipeTexts.en.saving);

  answers[0]?.("the answer");

  expect(await sent).toEqual({ kind: "ok", data: "the answer" });
  await expect.poll(() => request.current.message).toEqual({ status: { tone: "success", text: recipeTexts.en.saved } });
});
