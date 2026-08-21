import { Routes } from '@angular/router';
import { UploadComponent } from './components/upload/upload.component';
import { HistoryComponent } from './components/history/history.component';
import { ImageDetailComponent } from './components/image-detail/image-detail.component';

export const routes: Routes = [
  { path: '', redirectTo: 'upload', pathMatch: 'full' },
  { path: 'upload', component: UploadComponent },
  { path: 'history', component: HistoryComponent },
  { path: 'history/:id', component: ImageDetailComponent },
  { path: '**', redirectTo: 'upload' }
];
