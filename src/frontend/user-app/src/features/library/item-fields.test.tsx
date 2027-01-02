import { createRef, useState } from "react";
import type { ReactNode } from "react";
import { expect, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import type { ErrorLineProps } from "@/shared/forms";
import { I18nProvider } from "@/shared/i18n";
import { contactKinds } from "@/shared/library-view";
import type { ContactKind } from "@/shared/library-view";
import { ContactFields } from "./contact-fields";
import { contactFormValues, jobFormValues, newJobFormValues, profileFormValues } from "./item-values";
import type { FieldGroupProps } from "./item-values";
import { JobFields, NewJobFields } from "./job-fields";
import { ProfileFields } from "./profile-fields";

const hint = "Without https:// at the start, the app adds it.";

const kindNames = {
  Email: "E-mail",
  Phone: "Phone",
  LinkedIn: "LinkedIn",
  GitHub: "GitHub",
  Website: "Website",
  Other: "Other",
};

const valueLabels: Readonly<Record<ContactKind, string>> = {
  Email: "E-mail address",
  Phone: "Phone number",
  LinkedIn: "Link address",
  GitHub: "Link address",
  Website: "Link address",
  Other: "Link address",
};

/**
 * The keyboard of each kind, which is also what the browser may fill in.
 */
const keyboards: Readonly<Record<ContactKind, string>> = {
  Email: "email",
  Phone: "tel",
  LinkedIn: "url",
  GitHub: "url",
  Website: "url",
  Other: "url",
};

/**
 * What a group of fields gets from the page of a test: everything but the inputs.
 */
type GroupProps<Values, Field extends string> = Omit<FieldGroupProps<Values, Field>, "inputs">;

/**
 * The props of {@link ValuesHolder}.
 */
interface ValuesHolderProps<Values, Field extends string> {
  /** What the fields hold at first. */
  readonly start: Values;

  /** The error line of every field. */
  readonly lineOf: (field: Field) => ErrorLineProps;

  /** Called with the fields of each change. */
  readonly onChanged: (fields: readonly Field[]) => void;

  /** Builds the group of fields. */
  readonly children: (group: GroupProps<Values, Field>) => ReactNode;
}

/**
 * Holds the values of a group of fields, as the form of a page does.
 */
const ValuesHolder = <Values, Field extends string>({
  start,
  lineOf,
  onChanged,
  children,
}: ValuesHolderProps<Values, Field>) => {
  const [values, setValues] = useState(start);
  return children({
    values,
    lineOf,
    onChange: (change, fields) => {
      setValues((last) => ({ ...last, ...change }));
      onChanged(fields);
    },
  });
};

/**
 * Renders a group of fields in a column of 400 px.
 *
 * @param start - What the fields hold at first.
 * @param children - Builds the group of fields.
 * @param lineOf - Gives the error line of a field; no line when absent.
 * @returns The screen, the spy on the changed fields, and the labels in their order.
 */
const renderGroup = async <Values, Field extends string>(
  start: Values,
  children: (group: GroupProps<Values, Field>) => ReactNode,
  lineOf: (field: Field) => ErrorLineProps = () => ({}),
) => {
  const onChanged = vi.fn<(fields: readonly Field[]) => void>();
  const screen = await render(
    <I18nProvider>
      <div style={{ width: "400px" }}>
        <ValuesHolder start={start} lineOf={lineOf} onChanged={onChanged}>
          {children}
        </ValuesHolder>
      </div>
    </I18nProvider>,
  );
  const labels = () => Array.from(screen.container.querySelectorAll("label"), ({ textContent }) => textContent);
  const field = (label: string) => screen.getByLabelText(label, { exact: true });
  return { screen, onChanged, labels, field };
};

const input = () => createRef<HTMLInputElement>();

const contactInputs = { type: createRef<HTMLSelectElement>(), label: input(), value: input() };

const jobInputs = { company: input(), description: input() };

const newJobInputs = {
  ...jobInputs,
  "role.title": input(),
  "role.location": input(),
  "role.start": input(),
  "role.end": input(),
};

const renderContact = (start = contactFormValues()) =>
  renderGroup(start, (group: GroupProps<typeof start, "type" | "label" | "value">) => (
    <ContactFields {...group} inputs={contactInputs} />
  ));

const renderNewJob = (lineOf?: (field: keyof typeof newJobInputs) => ErrorLineProps) =>
  renderGroup(newJobFormValues(), (group) => <NewJobFields {...group} inputs={newJobInputs} />, lineOf);

test("the profile has the full name and the location, in this order", async () => {
  const inputs = { fullName: input(), location: input() };
  const { labels, field } = await renderGroup(profileFormValues(), (group) => (
    <ProfileFields {...group} inputs={inputs} />
  ));
  const [fullName, location] = [field("Full name"), field("Location (optional)")];

  expect(labels()).toEqual(["Full name", "Location (optional)"]);
  await expect.element(fullName).toHaveValue("");
  await expect.element(fullName).toHaveAttribute("autocomplete", "name");
  await expect.element(fullName).toBeRequired();
  await expect.element(location).toHaveValue("");
  await expect.element(location).toHaveAttribute("autocomplete", "off");
  await expect.element(location).not.toBeRequired();
  expect([inputs.fullName.current, inputs.location.current]).toEqual([fullName.element(), location.element()]);
});

test("starts a new contact with E-mail", async () => {
  const { labels, field, screen } = await renderContact();

  await expect.element(field("Kind")).toHaveDisplayValue("E-mail");
  await expect.element(field("E-mail address")).toHaveValue("");
  expect(labels()).toEqual(["Kind", "E-mail address"]);
  const choices = Array.from(screen.container.querySelectorAll("option"), ({ textContent }) => textContent);
  expect(choices).toEqual(Object.values(kindNames));
});

test("asks for a label only for the kind Other", async () => {
  const { labels, field } = await renderContact();

  for (const kind of contactKinds) {
    await userEvent.selectOptions(field("Kind"), kindNames[kind]);
    const expected = kind === "Other" ? ["Kind", "Label", valueLabels[kind]] : ["Kind", valueLabels[kind]];

    await expect.poll(labels).toEqual(expected);
  }
  await expect.element(field("Label")).toBeRequired();
  await expect.element(field("Label")).toHaveAttribute("autocomplete", "off");
});

test.for(contactKinds)("names the value field after the kind, and asks for its keyboard: %s", async (type) => {
  const { field } = await renderContact({ ...contactFormValues(), type });
  const value = field(valueLabels[type]);
  const keyboard = keyboards[type];

  await expect.element(value).toBeRequired();
  await expect.element(value).toHaveAttribute("inputmode", keyboard);
  await expect.element(value).toHaveAttribute("autocomplete", keyboard);
});

test("keeps what was typed when the kind changes", async () => {
  const typed = "  españa@correo.example.test ";
  const { field, onChanged } = await renderContact();
  await userEvent.fill(field("E-mail address"), typed);
  await userEvent.selectOptions(field("Kind"), "Other");
  await userEvent.fill(field("Label"), "Portfolio");

  await expect.element(field("Link address")).toHaveValue(typed);

  await userEvent.selectOptions(field("Kind"), "Phone");
  await expect.element(field("Phone number")).toHaveValue(typed);
  await userEvent.selectOptions(field("Kind"), "Other");

  await expect.element(field("Link address")).toHaveValue(typed);
  await expect.element(field("Label")).toHaveValue("Portfolio");
  expect(onChanged).toHaveBeenLastCalledWith(["type", "label", "value"]);
});

test.for(contactKinds)("shows the hint under a link address only: %s", async (type) => {
  const { field } = await renderContact({ ...contactFormValues(), type });
  const value = field(valueLabels[type]);

  await expect.element(value).toBeVisible();
  if (type === "Email" || type === "Phone") {
    await expect.element(value).not.toHaveAccessibleDescription();
  } else {
    await expect.element(value).toHaveAccessibleDescription(hint);
  }
});

test.for(contactKinds)("turns spelling help and capital letters off for an address: %s", async (type) => {
  const { field } = await renderContact({ ...contactFormValues(), type });
  const value = field(valueLabels[type]);

  await expect.element(value).toBeVisible();
  if (type === "Phone") {
    await expect.element(value).not.toHaveAttribute("spellcheck");
  } else {
    await expect.element(value).toHaveAttribute("spellcheck", "false");
    await expect.element(value).toHaveAttribute("autocapitalize", "none");
  }
});

test("shows First role above the role fields of a new job and no such line in the edit form", async () => {
  const edit = await renderGroup(jobFormValues(), (group) => <JobFields {...group} inputs={jobInputs} />);

  expect(edit.labels()).toEqual(["Company", "One-line description (optional)"]);
  await expect.element(edit.screen.getByText("First role")).not.toBeInTheDocument();
  await edit.screen.unmount();

  const { labels, field, screen } = await renderNewJob();
  const firstRole = screen.getByText("First role", { exact: true });

  expect(labels().slice(0, 4)).toEqual([
    "Company",
    "One-line description (optional)",
    "Role title",
    "Location (optional)",
  ]);
  expect(firstRole.element().tagName).toBe("P");
  await expect.element(firstRole).toHaveStyle({ fontSize: "15px", fontWeight: "700" });
  const [line, above, below] = [firstRole, field("One-line description (optional)"), field("Role title")].map((part) =>
    part.element().getBoundingClientRect(),
  );
  expect(line?.top).toBeGreaterThan(above?.bottom ?? Infinity);
  expect(line?.bottom).toBeLessThan(below?.top ?? 0);
});

test("the fields of a job ask for the company and leave the description open", async () => {
  const { field } = await renderGroup(jobFormValues(), (group) => <JobFields {...group} inputs={jobInputs} />);
  const [company, description] = [field("Company"), field("One-line description (optional)")];

  await expect.element(company).toBeRequired();
  await expect.element(description).not.toBeRequired();
  for (const part of [company, description]) {
    await expect.element(part).toHaveValue("");
    await expect.element(part).toHaveAttribute("autocomplete", "off");
  }
});

test("a new job keeps the values of its role and names each field of the role with its prefix", async () => {
  const { field, onChanged } = await renderNewJob((name) => ({ error: `Line of ${name}` }));
  const named = [
    ["Company", "company"],
    ["One-line description (optional)", "description"],
    ["Role title", "role.title"],
    ["Location (optional)", "role.location"],
    ["Start year", "role.start"],
    ["End year", "role.end"],
  ] as const;

  for (const [label, name] of named) {
    await userEvent.fill(field(label), name);

    await expect.element(field(label)).toHaveAccessibleDescription(`Line of ${name}`);
    expect(onChanged).toHaveBeenLastCalledWith([name]);
    expect(newJobInputs[name].current).toBe(field(label).element());
  }
  for (const [label, name] of named) {
    await expect.element(field(label)).toHaveValue(name);
  }
});

test("no field of a form limits the length of a text", async () => {
  const contact = await renderContact({ ...contactFormValues(), type: "Other" });
  const job = await renderNewJob();

  const inputs = [contact, job].flatMap(({ screen }) => Array.from(screen.container.querySelectorAll("input")));
  expect(inputs).toHaveLength(9);
  expect(inputs.filter((element) => element.hasAttribute("maxlength"))).toEqual([]);
});
