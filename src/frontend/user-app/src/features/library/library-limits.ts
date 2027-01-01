/**
 * The bounds of a library, as the server has them. They are copies of the constants of `LibraryLimits` in `Library/`,
 * of `FormattedText` and `LinkAddress` in `Text/`, and of `PartialDate` in `Dates/` of the backend project
 * `ResumeConstructor.Core.Domain`; the two sides change together. A length is counted in UTF-16 characters, on the
 * value as the server stores it. The server checks every bound again.
 */
export const libraryLimits = {
  /** The greatest length of a name, a company, a title, a location and a label. */
  name: 200,

  /** The greatest length of the description of a job. */
  description: 300,

  /** The greatest length of a phone number. */
  phone: 50,

  /** The greatest length of a link address. */
  link: 1000,

  /** The greatest length of the text of a bullet, without its link addresses. */
  bulletText: 2000,

  /** The greatest number of parts of a bullet with different marks. */
  bulletRuns: 80,

  /** The greatest length of a bullet together with its link addresses. */
  bulletCharacters: 4000,

  /** The greatest number of items in one list. */
  itemsInList: 200,

  /** The greatest number of items in one library. */
  itemsInLibrary: 2000,

  /** The earliest year of a date. */
  firstYear: 1900,

  /** The latest year of a date. */
  lastYear: 2100,
} as const;
