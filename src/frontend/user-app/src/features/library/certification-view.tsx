import { CertificationLines } from "@/shared/library-view";
import type { CertificationLinesProps } from "@/shared/library-view";
import styles from "./item-text.module.css";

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
