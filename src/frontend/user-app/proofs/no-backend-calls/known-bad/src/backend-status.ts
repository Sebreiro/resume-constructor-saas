export const fetchBackendStatus = async (): Promise<Response> => fetch("/health");
