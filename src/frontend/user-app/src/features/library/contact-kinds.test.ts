import { expect, test } from "vitest";
import { ContactType } from "@/api";
import { contactKindNames, contactLookOf } from "./contact-kinds";
import { contactKinds, contactValueKinds } from "./item-values";

const startOfLongAddress = "https://ada.example.test/";

/**
 * An address as long as the longest one a contact can have.
 */
const longAddress = startOfLongAddress + "a".repeat(1000 - startOfLongAddress.length);

test("has an entry for every value of the client", () => {
  const values = ContactType.options;

  expect(contactKinds).toEqual(["Email", "Phone", "LinkedIn", "GitHub", "Website", "Other"]);
  expect(values).toEqual(contactKinds);
  expect(Object.keys(contactKindNames)).toEqual(values);
  expect(Object.keys(contactValueKinds)).toEqual(values);
});

test.for(["LinkedIn", "GitHub", "Website", "Other"])(
  "the value of the kind %s is a link only for an address that passes the check",
  (type) => {
    const hrefOf = (value: string): string | undefined => contactLookOf({ type, value }).href;

    expect(hrefOf("http://ada.example.test")).toBe("http://ada.example.test");
    expect(longAddress).toHaveLength(1000);
    expect(hrefOf(longAddress)).toBe(longAddress);
    expect(
      [
        "javascript:alert(1)",
        "JavaScript:alert(1)",
        " javascript:alert(1)",
        "java\tscript:alert(1)",
        "javascript://example.test/%0Aalert(1)",
        "data:text/html,<script>alert(1)</script>",
        "vbscript:msgbox(1)",
        "blob:https://example.test/1",
        "file:///etc/passwd",
        "mailto:ada@example.test",
        "//ada.example.test",
        "/account",
        "ada.example.test",
        "https://example.test@evil.test",
        "",
      ].map(hrefOf),
    ).toEqual(Array.from({ length: 15 }, () => undefined));
  },
);

test.for(["Email", "Phone"])("the value of the kind %s is never a link", (type) => {
  expect(contactLookOf({ type, value: "https://ada.example.test" }).href).toBeUndefined();
});

test.for(["Fax", "toString", "constructor", ""])(
  "a kind the app does not know, such as %s, has the name of Other and no link",
  (type) => {
    expect(contactLookOf({ type, value: "https://ada.example.test" })).toEqual({ name: "other", href: undefined });
  },
);
