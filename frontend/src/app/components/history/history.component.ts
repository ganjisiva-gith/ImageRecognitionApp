import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ImageService } from '../../services/image.service';
import { ImageListItem } from '../../models/image-record.model';

@Component({
  selector: 'app-history',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './history.component.html',
  styleUrl: './history.component.css'
})
export class HistoryComponent implements OnInit {
  items: ImageListItem[] = [];
  loading = true;
  errorMessage: string | null = null;
  processingIds = new Set<string>();

  constructor(private imageService: ImageService) {}

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading = true;
    this.imageService.getHistory().subscribe({
      next: (items) => {
        this.items = items;
        this.loading = false;
      },
      error: () => {
        this.errorMessage = 'Failed to load history. Is the backend running?';
        this.loading = false;
      }
    });
  }

  getFileUrl(id: string) {
    return this.imageService.getFileUrl(id);
  }

  reprocess(item: ImageListItem, event: Event) {
    event.stopPropagation();
    event.preventDefault();
    this.processingIds.add(item.id);
    this.imageService.reprocess(item.id).subscribe({
      next: (updated) => {
        const idx = this.items.findIndex((i) => i.id === item.id);
        if (idx > -1) {
          this.items[idx] = {
            ...this.items[idx],
            status: updated.status,
            aiSummary: updated.aiSummary,
            processedAtUtc: updated.processedAtUtc
          };
        }
        this.processingIds.delete(item.id);
      },
      error: () => this.processingIds.delete(item.id)
    });
  }

  delete(item: ImageListItem, event: Event) {
    event.stopPropagation();
    event.preventDefault();
    if (!confirm(`Delete "${item.originalFileName}"? This cannot be undone.`)) return;

    this.imageService.delete(item.id).subscribe({
      next: () => (this.items = this.items.filter((i) => i.id !== item.id))
    });
  }

  formatBytes(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }
}
