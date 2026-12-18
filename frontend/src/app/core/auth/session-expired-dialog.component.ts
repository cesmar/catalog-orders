import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule } from '@angular/material/dialog';

/** Tells the user the session ended. It only closes with the button, then the app goes to the login. */
@Component({
  selector: 'app-session-expired-dialog',
  imports: [MatDialogModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>Sesión expirada</h2>
    <mat-dialog-content>
      Tu sesión ha expirado. Inicia sesión nuevamente para continuar.
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-flat-button mat-dialog-close cdkFocusInitial>Aceptar</button>
    </mat-dialog-actions>
  `,
})
export class SessionExpiredDialogComponent {}
