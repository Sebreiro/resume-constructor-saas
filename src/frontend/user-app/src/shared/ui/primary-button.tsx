import { Button } from "./button";
import type { ButtonProps } from "./button";

/**
 * The props of {@link PrimaryButton}: those of {@link Button} without `variant`, which the variant fixes.
 */
export type PrimaryButtonProps = Omit<ButtonProps, "variant">;

/**
 * The filled button for the one primary action of a view. A variant of {@link Button} with `variant="filled"` fixed
 * and no logic of its own.
 *
 * @param props - The size and the native button attributes.
 * @returns The filled button.
 */
export const PrimaryButton = (props: PrimaryButtonProps) => <Button {...props} variant="filled" />;
