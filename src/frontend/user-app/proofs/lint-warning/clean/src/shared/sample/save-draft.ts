const saveDraft = async (text: string): Promise<number> => {
  await Promise.resolve();
  return text.length;
};

/**
 * Saves a draft and waits for the save. Nothing here breaks the rule the proof lowers to a warning.
 *
 * @param text - The draft text.
 * @returns The number of characters saved.
 */
export const startSaving = async (text: string): Promise<number> => await saveDraft(text);
