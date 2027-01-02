import { useId } from "react";
import type { ReactNode } from "react";
import type { SectionChoice } from "@/shared/resume";
import { Choice, ChoiceList } from "./choice-list";
import type { ChoiceDrawing } from "./choice-list";
import { boxIdOf } from "./choice-texts";
import styles from "./choices-part.module.css";
import { sectionNames } from "./section-names";

/**
 * The props of {@link HeadedSection}.
 */
export interface HeadedSectionProps {
  /** The name of the section in the address of the page, after `#`. */
  readonly address: string;

  /** The text of its heading. */
  readonly heading: string;

  /** What stands under the heading. */
  readonly children: ReactNode;
}

/**
 * A section of the choices with a heading of the page: a region with that name, which its address and a link lead to.
 * The heading takes focus from code.
 *
 * @param props - The address, the heading and the content.
 * @returns The region.
 */
export const HeadedSection = ({ address, heading, children }: HeadedSectionProps) => {
  const headingId = useId();

  return (
    <section id={address} className={styles["section"]} aria-labelledby={headingId}>
      <h3 id={headingId} className={styles["sectionHeading"]} tabIndex={-1}>
        {heading}
      </h3>
      {children}
    </section>
  );
};

/**
 * The props of {@link ChoiceSection}.
 */
export interface ChoiceSectionProps {
  /** The section. */
  readonly section: SectionChoice;

  /** What its choices are drawn with. */
  readonly drawing: ChoiceDrawing;
}

/**
 * An own section: the heading is the label of its checkbox. The box names the region, so focus that goes to the section
 * is on the box, which a user can tick at once. An own section with nothing in it is its heading alone.
 */
const OwnSection = ({ section, drawing }: ChoiceSectionProps & { readonly section: { readonly kind: "Own" } }) => {
  const { own, items } = section;

  return (
    <section id={`section-${own.id}`} className={styles["section"]} aria-labelledby={boxIdOf(own.id)}>
      <Choice choice={own} look="heading" drawing={drawing} />
      {items.length === 0 ? null : (
        <div className={styles["card"]}>
          <ChoiceList choices={items} parentName={drawing.texts.headingOf(section)} drawing={drawing} />
        </div>
      )}
    </section>
  );
};

/**
 * One section of the choices: its heading, and one card with the choices in it.
 *
 * @param props - The section and what it is drawn with.
 * @returns The region of the section.
 */
export const ChoiceSection = ({ section, drawing }: ChoiceSectionProps) =>
  section.kind === "Own" ? (
    <OwnSection section={section} drawing={drawing} />
  ) : (
    <HeadedSection address={sectionNames[section.kind].address} heading={drawing.texts.headingOf(section)}>
      <div className={styles["card"]}>
        <ChoiceList choices={section.items} parentName={undefined} drawing={drawing} />
      </div>
    </HeadedSection>
  );
