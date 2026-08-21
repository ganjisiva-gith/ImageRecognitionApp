import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ImageDetail, ImageListItem } from '../models/image-record.model';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class ImageService {
  private baseUrl = `${environment.apiUrl}/images`;

  constructor(private http: HttpClient) {}

  upload(file: File): Observable<ImageDetail> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<ImageDetail>(`${this.baseUrl}/upload`, formData);
  }

  getHistory(page = 1, pageSize = 20): Observable<ImageListItem[]> {
    return this.http.get<ImageListItem[]>(`${this.baseUrl}?page=${page}&pageSize=${pageSize}`);
  }

  getById(id: string): Observable<ImageDetail> {
    return this.http.get<ImageDetail>(`${this.baseUrl}/${id}`);
  }

  getFileUrl(id: string): string {
    return `${this.baseUrl}/${id}/file`;
  }

  reprocess(id: string): Observable<ImageDetail> {
    return this.http.post<ImageDetail>(`${this.baseUrl}/${id}/reprocess`, {});
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
