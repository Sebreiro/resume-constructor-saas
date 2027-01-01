import { expect, test } from "vitest";
import { isSafeLink, isSafeWebLink, withScheme } from "./safe-link";

const webAddresses = [
  "https://example.test",
  "http://example.test/a?b=c#d",
  "HTTPS://EXAMPLE.TEST",
  "https://example.test:8443/a",
  "https://example.test/@ada",
  "https://bücher.example/straße",
];

const mailAddresses = [
  "mailto:ada@example.test",
  "MAILTO:ada@example.test",
  "mailto:ada@example.test?subject=x",
  "mailto:a@example.test?subject=x",
  "mailto:a@example.test?subject=x&body=a%0D%0Ab",
  "mailto:a@example.test?SUBJECT=x&body=y",
  "mailto:a@example.test?body=y",
  "mailto:a@example.test?subject",
];

const refusedAddresses = [
  "javascript:alert(1)",
  "JaVaScRiPt:alert(1)",
  "data:text/html,x",
  "ftp://example.test",
  "file:///x",
  " https://example.test",
  "https://example.test ",
  "java\tscript:alert(1)",
  "java\nscript:alert(1)",
  "ht\ttps://example.test",
  "ht\ntps://example.test",
  "https://example.test/\u0000",
  "https://example.test/\u0085",
  "https://",
  "https:///x",
  "https://?x",
  "https:example.test",
  "//example.test",
  "example.test",
  "https://@example.test",
  "https://ada@example.test",
  "https://ada:x@example.test",
  "https://example.test/a b",
  "https://example.test/a\u00a0b",
  "https://example.test\\@other.test",
  "https://example.test:port",
  "mailto:",
  "mailto:no-address",
  "mailto:ada@example",
  "mailto:ada@.test",
  "mailto:ada@example.",
  "mailto:ada@.mail.example.test",
  "mailto:ada@mail.example.test.",
  "mailto:ada@grace@example.test",
  `mailto:${"a".repeat(254)}@example.test`,
  "mailto:one%40example.test,two@example.test",
  "mailto:a%2Cb@example.test",
  "mailto:a,b@example.test",
  "mailto:a;b@example.test",
  "mailto:a@example.test?bcc=b@example.test",
  "mailto:a@example.test?cc=b@example.test",
  "mailto:a@example.test?to=b@example.test",
  "mailto:a@example.test?BCC=b@example.test",
  "mailto:a@example.test?subject=x&bcc=b@example.test",
  "mailto:a@example.test?%62cc=b@example.test",
  "mailto:a@example.test?subject=x&%62cc=b@example.test",
  "mailto:a@example.test?subjects=x",
  "mailto:a@example.test?\u017fubject=x",
  "mailto:a@example.test?",
  "mailto:a@example.test?subject=x&",
  "mailto:a@example.test?subject=x%0D%0ABcc:b@example.test",
  "mailto:a@example.test?body=y&SUBJECT=x%0aBcc:b@example.test",
  "",
];

test.each([...webAddresses, ...mailAddresses])("accepts the link address %j", (address) => {
  expect(isSafeLink(address)).toBe(true);
});

test.each(refusedAddresses)("refuses the link address %j", (address) => {
  expect(isSafeLink(address)).toBe(false);
  expect(isSafeWebLink(address)).toBe(false);
});

test.each(webAddresses)("accepts the web address %j", (address) => {
  expect(isSafeWebLink(address)).toBe(true);
});

test.each(mailAddresses)("refuses the mail address %j as a web address", (address) => {
  expect(isSafeWebLink(address)).toBe(false);
});

test.each([
  ["example.test", "https://example.test"],
  ["www.example.test/a?b=c", "https://www.example.test/a?b=c"],
  ["example.test:8443", "https://example.test:8443"],
  ["example.test/a:1", "https://example.test/a:1"],
  ["https://example.test", "https://example.test"],
  ["HTTP://example.test", "HTTP://example.test"],
  ["mailto:ada@example.test", "mailto:ada@example.test"],
  ["javascript:alert(1)", "javascript:alert(1)"],
  ["tel:123", "tel:123"],
  ["", ""],
])("puts https:// in front of an address without a scheme and leaves every other one: %j", (typed, expected) => {
  expect(withScheme(typed)).toBe(expected);
});
