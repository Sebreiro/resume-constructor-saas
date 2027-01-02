import { Button } from "@/shared/ui";
import type { ButtonProps } from "@/shared/ui";
import type { ResumeButtonPlace, ResumesPage } from "./resumes-page";

/**
 * The element ids of the texts of a resume that name a button of its row.
 */
export interface ResumeTextIds {
  /** The id of the name. */
  readonly nameId: string;

  /** The id of the line with the moment the resume was made. */
  readonly momentId: string;
}

/**
 * The props of {@link OpenButton}: the look and the text of the button, and what it opens.
 */
export interface OpenButtonProps extends Pick<ButtonProps, "variant" | "size" | "children"> {
  /** The page. */
  readonly page: Pick<ResumesPage, "openPart" | "idOf">;

  /** What the button opens, which also names the button for the focus. */
  readonly place: ResumeButtonPlace;

  /** The resume the button belongs to; nothing for the button above the list. */
  readonly resume?: ResumeTextIds;
}

/**
 * A button of the page that opens a form or a question. A changed form elsewhere holds the press. While a request runs
 * the button is unavailable and keeps focus.
 *
 * A button of a row has the name of its resume in its own name, and the moment as its description, because names may
 * repeat.
 *
 * @param props - The page, the place, the look, the text and the resume.
 * @returns The button.
 */
export const OpenButton = ({ page: { openPart, idOf }, place, resume, ...look }: OpenButtonProps) => {
  const id = idOf(place);

  return (
    <Button
      {...look}
      id={id}
      aria-labelledby={resume && `${id} ${resume.nameId}`}
      aria-describedby={resume?.momentId}
      aria-disabled={openPart.isWaiting}
      onClick={() => {
        openPart.press(() => {
          openPart.open(place);
        });
      }}
    />
  );
};
