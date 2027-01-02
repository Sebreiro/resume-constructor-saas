import { useDateTexts } from "@/shared/library-view";
import { StoredLink } from "./web-link";
import styles from "./item-text.module.css";

/**
 * The props of {@link CertificationLines}. Each value may be missing: then it is left out or null.
 */
export interface CertificationLinesProps {
  /** Who issued it. */
  readonly issuer: string | null | undefined;

  /** The written form of the date it was issued on. */
  readonly issued: string | null | undefined;

  /** The written form of the last date it is valid on. */
  readonly expires: string | null | undefined;

  /** The address of its page. */
  readonly link: string | null | undefined;
}

/**
 * What stands under the name of a certification, each only when it is given: who issued it, when, until when it is
 * valid, and its link. An address that is not safe is plain text.
 *
 * @param props - The values.
 * @returns The lines.
 */
export const CertificationLines = ({ issuer, issued, expires, link }: CertificationLinesProps) => {
  const { issuedText, validUntilText } = useDateTexts();

  return (
    <>
      {issuer == null ? null : (
        <p className={styles["line"]} dir="auto">
          {issuer}
        </p>
      )}
      {issued == null ? null : <p className={styles["line"]}>{issuedText(issued)}</p>}
      {expires == null ? null : <p className={styles["line"]}>{validUntilText(expires)}</p>}
      {link == null ? null : (
        <p className={styles["line"]} dir="auto">
          <StoredLink address={link} />
        </p>
      )}
    </>
  );
};

/**
 * The props of {@link CertificationText}.
 */
export interface CertificationTextProps extends CertificationLinesProps {
  /** The name of the certification. */
  readonly name: string;
}

/**
 * A certification as it is read: its name, and under it what else is known of it.
 *
 * @param props - The name and the values.
 * @returns The lines.
 */
export const CertificationText = ({ name, ...lines }: CertificationTextProps) => (
  <div>
    <p className={styles["name"]} dir="auto">
      {name}
    </p>
    <CertificationLines {...lines} />
  </div>
);
