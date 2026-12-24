const saveDraft = async (text: string): Promise<number> => {
  await Promise.resolve();
  return text.length;
};

/**
 * Starts saving a draft and drops the promise. The proof lowers the rule this breaks to a warning.
 *
 * @param text - The draft text.
 */
export const startSaving = (text: string): void => {
  saveDraft(text);
};
