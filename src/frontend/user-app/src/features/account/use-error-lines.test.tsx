import { useRef, useState } from "react";
import { expect, onTestFinished, test } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import { useErrorLines } from "./use-error-lines";
import type { ErrorLines, FieldErrorsOf } from "./use-error-lines";

type ProbeField = "email" | "password";

type ProbeLines = ErrorLines<ProbeField>;

const fields = ["email", "password"] as const;

const texts = {
  emailRequired: "Enter your e-mail address.",
  passwordTooShort: "The password needs 14 characters or more.",
  passwordRequired: "Enter a password.",
  emailRequiredInSpanish: "Escribe tu correo electrónico.",
} as const;

const bothFail: FieldErrorsOf<ProbeField> = {
  email: { code: "Required" },
  password: { code: "TooShort", limit: 14 },
};

const passwordFails: FieldErrorsOf<ProbeField> = { password: { code: "Required" } };

/**
 * What a button of the probe does with the hook; the name of the action is the name of its button.
 */
const actions = {
  "Show both": (lines: ProbeLines) => lines.show(bothFail),
  "Show the password": (lines: ProbeLines) => lines.show(passwordFails),
  "Show none": (lines: ProbeLines) => lines.show({}),
  "Hide the e-mail": (lines: ProbeLines) => {
    lines.hide("email");
  },
  "Refused by the server": (lines: ProbeLines) => {
    lines.showRefused({ kind: "fieldErrors", errors: { password: { code: "Required" } } });
  },
  "Failed request": (lines: ProbeLines) => {
    lines.showRefused({ kind: "failed" });
  },
  "No outcome": (lines: ProbeLines) => {
    lines.showRefused(undefined);
  },
} as const;

type ActionName = keyof typeof actions;

const actionNames = Object.keys(actions).filter((name): name is ActionName => name in actions);

/**
 * The props of {@link Probe}.
 */
interface ProbeProps {
  /** The action a submit of the form runs, as Enter in a field does. */
  readonly onEnter: ActionName;
}

/**
 * A form reduced to the hook: two fields that show their lines, one button for each action, the submit button, and
 * the last answer of an action as text. Enter in a field runs the action of the submit, with focus still in the
 * field.
 *
 * @param props - The action of a submit.
 * @returns The form.
 */
const Probe = ({ onEnter }: ProbeProps) => {
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);
  const lines = useErrorLines(fields, { email: emailRef, password: passwordRef });
  const [answer, setAnswer] = useState<unknown>("none");

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        setAnswer(actions[onEnter](lines));
      }}
    >
      <TextField ref={emailRef} label="E-mail" {...lines.lineOf("email")} />
      <TextField ref={passwordRef} label="Password" {...lines.lineOf("password")} />
      {actionNames.map((name) => (
        <button
          key={name}
          type="button"
          onClick={() => {
            setAnswer(actions[name](lines));
          }}
        >
          {name}
        </button>
      ))}
      <button type="submit">Submit</button>
      <p data-testid="answer">{String(answer)}</p>
    </form>
  );
};

/**
 * Renders the probe and gives a test its parts.
 *
 * @param onEnter - The action of a submit; it shows both errors when absent.
 * @returns The page, the two fields, the alerts, the last answer, and `button` for the button of an action.
 */
const renderProbe = async (onEnter: ActionName = "Show both") => {
  const screen = await render(<Probe onEnter={onEnter} />, { wrapper: I18nProvider });

  return {
    screen,
    email: screen.getByRole("textbox", { name: "E-mail" }),
    password: screen.getByRole("textbox", { name: "Password" }),
    alert: screen.getByRole("alert"),
    answer: screen.getByTestId("answer"),
    button: (name: ActionName) => screen.getByRole("button", { name, exact: true }),
  };
};

test("at first no field has a line", async () => {
  const { screen, email, password, alert } = await renderProbe();

  await expect.element(email).not.toHaveAttribute("aria-invalid");
  await expect.element(password).not.toHaveAttribute("aria-invalid");
  expect(alert.elements()).toHaveLength(0);
  expect(screen.container.querySelectorAll("[aria-describedby]")).toHaveLength(0);
});

test("show sets every line, moves focus to the first failed field and tells that a field failed", async () => {
  const { email, password, alert, answer, button } = await renderProbe();

  await button("Show both").click();

  await expect.element(email).toHaveAccessibleDescription(texts.emailRequired);
  await expect.element(password).toHaveAccessibleDescription(texts.passwordTooShort);
  await expect.element(email).toHaveFocus();
  await expect.element(answer).toHaveTextContent("true");
  expect(alert.elements()).toHaveLength(0);
});

test("show takes the place of the lines before it", async () => {
  const { email, password, button } = await renderProbe();
  await button("Show both").click();
  await expect.element(email).toHaveFocus();

  await button("Show the password").click();

  await expect.element(password).toHaveAccessibleDescription(texts.passwordRequired);
  await expect.element(password).toHaveFocus();
  await expect.element(email).not.toHaveAttribute("aria-invalid");
});

test("with focus already on the first failed field its line is an alert, a new element each time", async () => {
  const { email, password, alert } = await renderProbe();

  await email.click();
  await userEvent.keyboard("{Enter}");
  await expect.element(alert).toHaveTextContent(texts.emailRequired);
  const [firstAlert] = alert.elements();
  await userEvent.keyboard("{Enter}");

  await expect.poll(() => firstAlert?.isConnected).toBe(false);
  await expect.element(alert).toHaveTextContent(texts.emailRequired);
  await expect.element(email).toHaveFocus();
  await expect.element(password).toHaveAccessibleDescription(texts.passwordTooShort);
  expect(alert.elements()).toHaveLength(1);
});

test("with focus on a field that is not the first failed one no line is an alert", async () => {
  const { email, password, alert } = await renderProbe();

  await password.click();
  await userEvent.keyboard("{Enter}");

  await expect.element(email).toHaveFocus();
  await expect.element(email).toHaveAccessibleDescription(texts.emailRequired);
  expect(alert.elements()).toHaveLength(0);
});

test("with no error show removes every line, moves no focus and tells that no field failed", async () => {
  const { screen, email, answer, button } = await renderProbe();
  await button("Show both").click();
  await expect.element(email).toHaveFocus();

  await button("Show none").click();

  await expect.element(answer).toHaveTextContent("false");
  await expect.element(button("Show none")).toHaveFocus();
  expect(screen.container.querySelectorAll("[aria-invalid='true']")).toHaveLength(0);
});

test("hide removes the line of one field, and the other stays", async () => {
  const { email, password, button } = await renderProbe();
  await button("Show both").click();
  await expect.element(email).toHaveAccessibleDescription(texts.emailRequired);

  await button("Hide the e-mail").click();

  await expect.element(email).not.toHaveAttribute("aria-invalid");
  await expect.element(password).toHaveAccessibleDescription(texts.passwordTooShort);
});

test("showRefused shows the field errors of a refused request as show does", async () => {
  const { email, password, alert } = await renderProbe("Refused by the server");

  await password.click();
  await userEvent.keyboard("{Enter}");

  await expect.element(alert).toHaveTextContent(texts.passwordRequired);
  await expect.element(password).toHaveFocus();
  await expect.element(email).not.toHaveAttribute("aria-invalid");
});

test.for(["Failed request", "No outcome"] as const)("showRefused changes nothing for the outcome: %s", async (name) => {
  const { email, password, button } = await renderProbe();
  await button("Show both").click();
  await expect.element(email).toHaveFocus();

  await button(name).click();

  await expect.element(button(name)).toHaveFocus();
  await expect.element(email).toHaveAccessibleDescription(texts.emailRequired);
  await expect.element(password).toHaveAccessibleDescription(texts.passwordTooShort);
});

test("a line follows the language", async () => {
  onTestFinished(() => {
    window.localStorage.clear();
  });
  const { email, button } = await renderProbe();
  await button("Show both").click();

  await setLanguage("es");

  await expect.element(email).toHaveAccessibleDescription(texts.emailRequiredInSpanish);
});
