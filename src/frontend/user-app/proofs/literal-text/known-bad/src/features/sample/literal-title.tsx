/**
 * A title written in the component: its text and its `aria-label` are English literals, not texts of the translation
 * files read by their keys.
 *
 * @returns The heading.
 */
export const LiteralTitle = () => <h1 aria-label="The list of my resumes">My resumes</h1>;

/**
 * A title chosen in the component: both branches of the conditional are English literals, not texts of the
 * translation files read by their keys.
 *
 * @param props - Whether the resumes are the reader's own.
 * @returns The heading.
 */
export const ChosenTitle = ({ isMine }: { readonly isMine: boolean }) => (
  <h1>{isMine ? "My resumes" : "Resumes"}</h1>
);
