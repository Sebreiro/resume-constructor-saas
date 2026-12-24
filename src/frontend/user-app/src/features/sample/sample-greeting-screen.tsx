import { useQuery } from "@tanstack/react-query";
import { sampleGreetingQueryOptions, toRequestDisplayState } from "@/api";
import { PageTitle, PrimaryButton } from "@/shared/ui";
import styles from "./sample-greeting-screen.module.css";
import { useAbortReask } from "./use-abort-reask";

const pageTitle = "Sample greeting";

/**
 * The sample screen: reads the fake `getSampleGreeting` operation for the name "world" through the api
 * module's query options and shows the greeting and its mood. A failed request shows the shared mapper's message,
 * the server's trace id when it sent one, and "Try again", which repeats the request. An aborted request is not a
 * failure and not a result either, so the screen shows the loading line and asks again once; when that request is
 * aborted too, it shows the failed state with the mapper's fixed message. In development and tests the MSW worker
 * answers the request, so the screen never reaches a real backend. While loading and after a failure the
 * screen's page title is "Sample greeting". The loading line is a `status` live region and the failure message an
 * `alert`, so assistive technology announces them; the alert holds only the message, not the trace id or the button.
 *
 * @returns The page title with the loading line or the failure block, or the greeting with its mood.
 */
export const SampleGreetingScreen = () => {
  const query = useQuery(sampleGreetingQueryOptions({ name: "world" }));
  const { status, data, error, isFetching } = query;
  const { gaveUp, tryAgain } = useAbortReask(query);
  const failure = toRequestDisplayState(error, gaveUp ? "failed" : "none");

  if (status === "error" && failure.kind !== "none") {
    return (
      <section className={styles["failure"]}>
        <PageTitle>{pageTitle}</PageTitle>
        <p className={styles["text"]} role="alert">
          {failure.message}
        </p>
        {failure.traceId === undefined ? null : <p className={styles["trace"]}>Trace ID: {failure.traceId}</p>}
        <PrimaryButton disabled={isFetching} onClick={tryAgain}>
          Try again
        </PrimaryButton>
      </section>
    );
  }

  if (status !== "success") {
    return (
      <section className={styles["screen"]}>
        <PageTitle>{pageTitle}</PageTitle>
        <p className={styles["loading"]} role="status">
          Loading the greeting…
        </p>
      </section>
    );
  }

  return (
    <section className={styles["screen"]}>
      <PageTitle>{data.greeting}</PageTitle>
      <p className={styles["text"]}>Mood: {data.mood}</p>
    </section>
  );
};
