import { createApiClient } from '@commp/api-client';
import { createAuthApi } from './auth/authApi';
import { bearerMiddleware } from './auth/bearer';
import { secureRefreshTokenStore } from './auth/secureStore';
import { Session } from './auth/session';
import { apiUrl, theme } from './product';

/** One session and one API client per app process, bound to this product's API only. */
export const authApi = createAuthApi(apiUrl);
export const session = new Session(secureRefreshTokenStore(theme.key), (token) => authApi.refresh(token));
export const api = createApiClient(apiUrl);
api.use(bearerMiddleware(session));
