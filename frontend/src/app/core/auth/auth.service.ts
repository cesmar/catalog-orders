import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { Observable, finalize, map, shareReplay, tap } from 'rxjs';
import { LoginResponse, SessionUser } from '../models/api.models';
import { SessionExpiredDialogComponent } from './session-expired-dialog.component';

const TOKEN_KEY = 'auth.token';
const USER_KEY = 'auth.user';

/** valid: signed in. expired: there was a session that is no longer valid. anonymous: never signed in. */
export type SessionState = 'valid' | 'expired' | 'anonymous';

/**
 * Session of the user. The token and the user live in sessionStorage (S7): they are lost when the
 * tab closes. The storage is the source of truth; the signals are a copy for the templates.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);

  private readonly userSignal = signal<SessionUser | null>(null);
  // The notice that is open now: several requests can fail at once, but the user sees one.
  private notice$: Observable<void> | null = null;
  // The check at startup clears an expired token; remember it to show the notice.
  private expiredOnLoad = false;

  readonly user = this.userSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.userSignal() !== null);
  readonly isAdmin = computed(() => this.userSignal()?.role === 'Admin');

  constructor() {
    this.expiredOnLoad = this.check() === 'expired';
  }

  login(userName: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', { userName, password }).pipe(
      tap((response) => {
        sessionStorage.setItem(TOKEN_KEY, response.accessToken);
        sessionStorage.setItem(USER_KEY, JSON.stringify(response.user));
        this.userSignal.set(response.user);
        this.expiredOnLoad = false;
      }),
    );
  }

  logout(): void {
    this.clear();
    void this.router.navigate(['/login']);
  }

  /** The API rejected the token: tell the user, then close the session and go to the login. */
  expire(): void {
    this.notifyExpired().subscribe(() => {
      this.clear();
      void this.router.navigate(['/login']);
    });
  }

  /** Shows the informative modal. It emits when the user accepts it. Only one is open at a time. */
  notifyExpired(): Observable<void> {
    this.notice$ ??= this.dialog
      .open(SessionExpiredDialogComponent, { disableClose: true, width: '420px' })
      .afterClosed()
      .pipe(
        map(() => undefined),
        finalize(() => (this.notice$ = null)),
        shareReplay(1),
      );
    return this.notice$;
  }

  token(): string | null {
    return sessionStorage.getItem(TOKEN_KEY);
  }

  /** Reads the storage again: a token deleted by hand or past its `exp` ends the session. */
  check(): SessionState {
    const token = this.token();
    const user = this.readUser();

    if (token && user && !isExpired(token)) {
      if (this.userSignal()?.userName !== user.userName) {
        this.userSignal.set(user);
      }
      return 'valid';
    }

    const hadSession = this.userSignal() !== null || token !== null || this.expiredOnLoad;
    this.expiredOnLoad = false;
    this.clear();
    return hadSession ? 'expired' : 'anonymous';
  }

  private readUser(): SessionUser | null {
    try {
      const raw = sessionStorage.getItem(USER_KEY);
      return raw ? (JSON.parse(raw) as SessionUser) : null;
    } catch {
      return null;
    }
  }

  private clear(): void {
    sessionStorage.removeItem(TOKEN_KEY);
    sessionStorage.removeItem(USER_KEY);
    this.userSignal.set(null);
  }
}

/** True if the JWT cannot be read or its `exp` (seconds since 1970) has passed. */
function isExpired(token: string): boolean {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const { exp } = JSON.parse(atob(payload)) as { exp?: number };
    return typeof exp !== 'number' || exp * 1000 <= Date.now();
  } catch {
    return true;
  }
}
