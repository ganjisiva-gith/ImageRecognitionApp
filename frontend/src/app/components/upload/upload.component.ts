import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { ImageService } from '../../services/image.service';
import { ImageDetail } from '../../models/image-record.model';

@Component({
  selector: 'app-upload',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './upload.component.html',
  styleUrl: './upload.component.css'
})
export class UploadComponent {
  isDragging = false;
  selectedFile: File | null = null;
  previewUrl: string | null = null;
  uploading = false;
  errorMessage: string | null = null;
  result: ImageDetail | null = null;

  constructor(private imageService: ImageService, private router: Router) {}

  onDragOver(event: DragEvent) {
    event.preventDefault();
    this.isDragging = true;
  }

  onDragLeave(event: DragEvent) {
    event.preventDefault();
    this.isDragging = false;
  }

  onDrop(event: DragEvent) {
    event.preventDefault();
    this.isDragging = false;
    const files = event.dataTransfer?.files;
    if (files && files.length > 0) {
      this.handleFile(files[0]);
    }
  }

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.handleFile(input.files[0]);
    }
    input.value = '';
  }

  private handleFile(file: File) {
    if (!file.type.startsWith('image/')) {
      this.errorMessage = 'Please select a valid image file.';
      return;
    }

    this.errorMessage = null;
    this.result = null;
    this.selectedFile = file;

    const reader = new FileReader();
    reader.onload = () => (this.previewUrl = reader.result as string);
    reader.readAsDataURL(file);
  }

  upload() {
    if (!this.selectedFile) return;

    this.uploading = true;
    this.errorMessage = null;

    this.imageService.upload(this.selectedFile).subscribe({
      next: (res) => {
        this.result = res;
        this.uploading = false;
      },
      error: (err) => {
        this.errorMessage = typeof err?.error === 'string' ? err.error : 'Upload failed. Please try again.';
        this.uploading = false;
      }
    });
  }

  reset() {
    this.selectedFile = null;
    this.previewUrl = null;
    this.result = null;
    this.errorMessage = null;
  }

  viewHistory() {
    this.router.navigate(['/history']);
  }

  formatBytes(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }
}
