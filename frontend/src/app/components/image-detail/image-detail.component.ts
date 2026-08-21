import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { ImageService } from '../../services/image.service';
import { ImageDetail } from '../../models/image-record.model';

@Component({
  selector: 'app-image-detail',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './image-detail.component.html',
  styleUrl: './image-detail.component.css'
})
export class ImageDetailComponent implements OnInit {
  image: ImageDetail | null = null;
  loading = true;
  reprocessing = false;
  deleting = false;
  errorMessage: string | null = null;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private imageService: ImageService
  ) {}

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) this.load(id);
  }

  load(id: string) {
    this.loading = true;
    this.imageService.getById(id).subscribe({
      next: (img) => {
        this.image = img;
        this.loading = false;
      },
      error: () => {
        this.errorMessage = 'Image not found.';
        this.loading = false;
      }
    });
  }

  getFileUrl(): string {
    return this.image ? this.imageService.getFileUrl(this.image.id) : '';
  }

  reprocess() {
    if (!this.image) return;
    this.reprocessing = true;
    this.imageService.reprocess(this.image.id).subscribe({
      next: (img) => {
        this.image = img;
        this.reprocessing = false;
      },
      error: () => (this.reprocessing = false)
    });
  }

  delete() {
    if (!this.image || !confirm('Delete this image? This cannot be undone.')) return;
    this.deleting = true;
    this.imageService.delete(this.image.id).subscribe({
      next: () => this.router.navigate(['/history']),
      error: () => (this.deleting = false)
    });
  }

  goBack() {
    this.router.navigate(['/history']);
  }

  formatBytes(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }
}
