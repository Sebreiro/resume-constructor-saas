import { isSafeWebLink } from "@/shared/formatted-text";
import { TextLink } from "@/shared/ui";

/**
 * The props of {@link StoredLink}.
 */
export interface StoredLinkProps {
  /** The stored address. */
  readonly address: string;
}

/**
 * A stored address as it is read: a link in a new tab, which gets no handle on this page. The address is checked again
 * here, whatever checked it before it was stored: one that `isSafeWebLink` refuses, such as one that runs code when it
 * is pressed, is plain text.
 *
 * @param props - The address.
 * @returns The link, or the address as text.
 */
export const StoredLink = ({ address }: StoredLinkProps) =>
  isSafeWebLink(address) ? (
    <TextLink href={address} newTab>
      {address}
    </TextLink>
  ) : (
    address
  );
