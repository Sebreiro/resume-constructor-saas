import type { ItemChoice, ItemKind, NotShownReason, ResumePress, SectionMoves } from "@/shared/resume";
import type { ActionWords, ChoiceMoves } from "./choice-actions";
import styles from "./choice-row.module.css";
import { ChoiceRow } from "./choice-row";
import type { ChoiceLook } from "./choice-row";
import type { ChoiceTexts } from "./choice-texts";

/**
 * What every choice of the page is drawn with.
 */
export interface ChoiceDrawing {
  /** The texts of the choices. */
  readonly texts: ChoiceTexts;

  /** Gives the sentence of a reason that keeps a ticked item out. */
  readonly sentenceOf: (reason: NotShownReason) => string;

  /** The words of the place for actions. It is the same object at each drawing. */
  readonly words: ActionWords;

  /** Takes a press. It is the same function at each drawing. */
  readonly onPress: (press: ResumePress) => void;
}

/**
 * What a choice or a section says about its moves.
 */
export type ListedMoves = Pick<SectionMoves, "hasMoves" | "canMoveUp" | "canMoveDown">;

/**
 * Puts what a choice or a section says about its moves into one word.
 *
 * @param moves - What it says.
 * @returns The ways it can move.
 */
export const movesOf = ({ hasMoves, canMoveUp, canMoveDown }: ListedMoves): ChoiceMoves => {
  if (!hasMoves) {
    return "none";
  }
  const oneWay = canMoveUp ? "up" : "down";
  return canMoveUp && canMoveDown ? "both" : oneWay;
};

/**
 * The props of {@link Choice}.
 */
export interface ChoiceProps {
  /** The choice. */
  readonly choice: ItemChoice;

  /** How its name looks. */
  readonly look: ChoiceLook;

  /** What it says about its moves: the choice itself, or the section for the choice of an own section. */
  readonly movesFrom: ListedMoves;

  /** What it is drawn with. */
  readonly drawing: ChoiceDrawing;
}

/**
 * The kinds whose items are blocks of their own: the name is bold, and a line stands between two of them.
 */
const blockKinds: ReadonlySet<ItemKind> = new Set(["job", "skillGroup"]);

/**
 * One choice without the ones under it: it turns the choice into the finished texts of a {@link ChoiceRow}.
 *
 * @param props - The choice, its look, what says how it can move, and what it is drawn with.
 * @returns The row.
 */
export const Choice = ({ choice, look, movesFrom, drawing }: ChoiceProps) => (
  <ChoiceRow
    {...drawing.texts.linesOf(choice)}
    itemId={choice.id}
    look={look}
    isTicked={choice.isTicked}
    isNew={choice.isNew}
    notShown={choice.notShown && drawing.sentenceOf(choice.notShown)}
    moves={movesOf(movesFrom)}
    words={drawing.words}
    onPress={drawing.onPress}
  />
);

/**
 * The props of {@link ChoiceList}.
 */
export interface ChoiceListProps {
  /** The choices of one list, in the order of the resume. */
  readonly choices: readonly ItemChoice[];

  /** The short name of the item the list stands under; undefined for the list of a section, which has a heading. */
  readonly parentName: string | undefined;

  /** What the choices are drawn with. */
  readonly drawing: ChoiceDrawing;
}

const ChoiceEntry = ({ choice, drawing }: Pick<ChoiceProps, "choice" | "drawing">) => {
  const isBlock = blockKinds.has(choice.kind);

  return (
    <li className={styles[isBlock ? "block" : "entry"]}>
      <Choice choice={choice} look={isBlock ? "bold" : "plain"} movesFrom={choice} drawing={drawing} />
      {choice.children.length === 0 ? null : (
        <div className={styles["under"]}>
          <ChoiceList
            choices={choice.children}
            parentName={drawing.texts.linesOf(choice).shortName}
            drawing={drawing}
          />
        </div>
      )}
    </li>
  );
};

/**
 * A list of choices. What stands under an item in the library is a list inside the entry of that item, named by it.
 * Every entry is in the document, however many there are.
 *
 * @param props - The choices, the name of the item above them, and what they are drawn with.
 * @returns The list.
 */
export const ChoiceList = ({ choices, parentName, drawing }: ChoiceListProps) => (
  <ul className={styles["list"]} role="list" aria-label={parentName}>
    {choices.map((choice) => (
      <ChoiceEntry key={choice.id} choice={choice} drawing={drawing} />
    ))}
  </ul>
);
